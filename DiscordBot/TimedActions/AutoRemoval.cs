using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace DiscordBot.TimedActions;

internal static class AutoRemoval
{
    private const string LogMessageSource = "AutoRM";
    private const string COMMAND_NAME_SETTINGS = "settings";
    private const string SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE = "auto_remove manage";
    private const string SUB_COMMAND_NAME_AUTO_REMOVE_LOGGING = "auto_remove logging";

    private static readonly List<RemoveableMember> removableMembers = [];

    private static IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static ICommandInformationService CommandService { get; } = Program.Services.GetRequiredService<ICommandInformationService>();
    private static IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private static DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private static DiscordSocketClient SocketClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    [TaskRunner(nameof(AutoRemoval), minutes: 5, runOnStartup: true)]
    public static async Task RunRemovalTask()
    {
        await Logger.LogInformation("Checking AutoRemoval for all guilds.", LogMessageSource);

        IQueryable<DiscordGuild> enabledGuilds = DbContext.AutoRemovalSettings
            .Where(entry => entry.AutoRemovalEnabled)
            .Select(entry => entry.Guild);

        Role_AutoRemovalCondition[] activeConditions = await DbContext.Role_AutoRemovalConditions
            .Where(entry => enabledGuilds.Contains(entry.Guild))
            .Where(entry => entry.Enabled)
            .ToArrayAsync();

        foreach (Role_AutoRemovalCondition condition in activeConditions)
        {
            await LogStartConditionCheck(condition);

            if (SocketClient.GetGuild(condition.Guild.Id) is not SocketGuild guild)
            {
                await Logger.LogWarning($"Guild with Id: {condition.Guild.Id} could not be found.", LogMessageSource);
                continue;
            }

            if (await DbContext.AutoRemovalSettings.FirstOrDefaultAsync(settings => settings.Guild.Id == condition.Guild.Id) is not AutoRemovalSettings guildRemovalSettings)
            {
                await Logger.LogWarning($"AutoRemovalSettings for guild with Id: {condition.Guild.Id} could not be found.", LogMessageSource);
                continue;
            }

            if (guild.GetRole(condition.TargetRoleId) is not SocketRole role)
            {
                await HandleRoleNotFound(condition);
                continue;
            }

            bool wasLoggingEverUnsuccessful = false;
            await foreach (SocketGuildUser removedUser in HandleRemoval(condition, role))
            {
                if (wasLoggingEverUnsuccessful) continue;

                wasLoggingEverUnsuccessful = await LogRemovedUser(removedUser, role, condition, guildRemovalSettings);
            }
        }
    }

    private static async Task<bool> LogRemovedUser(SocketGuildUser removedUser, SocketRole role, Role_AutoRemovalCondition condition, AutoRemovalSettings settings)
    {
        if (settings.LoggingType is AutoRemoveLoggingType.Disabled) return false;
        
        SocketApplicationCommand manageCommand = await CommandService.GetCommandWithName(COMMAND_NAME_SETTINGS);
        string manageCommandMention = manageCommand.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE);
        string autoRemoveTypeString = condition.AutoRemoveType switch
        {
            AutoRemoveType.None => throw new InvalidOperationException("Wser wasn't removed as the remove type was set as 'None'."),
            AutoRemoveType.Kick => "kicking",
            AutoRemoveType.Ban => "banning",
            _ => throw new NotImplementedException()
        };

        StringBuilder messageBodyBuilder = new StringBuilder()
            .Append("**User:** ")
            .AppendLine(removedUser.Mention)
            .Append("**Date:** ")
            .AppendLine(DateTime.UtcNow.ToDiscordString(TimeFormat.ShortDate))
            .Append("**Actions Taken:** ")
            .Append("Automatic removal by ")
            .Append(autoRemoveTypeString)
            .Append(" of member due to rules set using the autoremoval system of bunny bot. Check ")
            .Append(manageCommandMention)
            .AppendLine(" to manage those settings.")
            .Append("**Reason: **")
            .Append("The user was assigned to the ")
            .Append(role.Mention)
            .Append(" role which is set to be removed automatically by this bot.");

        SocketGuild guild = removedUser.Guild;
        switch (settings.LoggingType)
        {
            case AutoRemoveLoggingType.ChatMessage:
                if (guild.GetTextChannel(settings.AutoRemoveLoggingChannel) is not SocketTextChannel textChannel)
                {
                    await HandleLoggingChannelInvalid(settings);
                    return false;
                }

                await textChannel.SendMessageAsync(messageBodyBuilder.ToString());
                break;

            case AutoRemoveLoggingType.ForumPost:
                if (guild.GetForumChannel(settings.AutoRemoveLoggingChannel) is not SocketForumChannel forumChannel)
                {
                    await HandleLoggingChannelInvalid(settings);
                    return false;
                }

                AutoRemovalForumTag[] removalTags = await DbContext.AutoRemovalForumTags
                    .Where(tag => tag.Guild.Id == guild.Id)
                    .Where(tag => tag.RemovalType == condition.AutoRemoveType)
                    .ToArrayAsync();

                ForumTag[] postTags = await ConvertTagsAndLogErrors(removalTags, forumChannel).ToArrayAsync();

                string forumPostTitle = $"{removedUser.Username} - {removedUser.Id} - {DateTime.UtcNow:d}";

                await forumChannel.CreatePostAsync(forumPostTitle, text: messageBodyBuilder.ToString(), tags: postTags);
                break;
        }

        return true;
    }

    private static async IAsyncEnumerable<ForumTag> ConvertTagsAndLogErrors(AutoRemovalForumTag[] removalTags, SocketForumChannel forumChannel)
    {
        foreach (AutoRemovalForumTag removalTag in removalTags)
        {
            ForumTag forumTag = forumChannel.Tags.FirstOrDefault(tag => tag.Id == removalTag.ForumTagId);
            if (forumTag.Id == 0L)
            {
                await HandleForumTagNotFound(removalTag, forumChannel.Mention);
                continue;
            }

            yield return forumTag;
        }
    }

    private static async IAsyncEnumerable<SocketGuildUser> HandleRemoval(Role_AutoRemovalCondition condition, SocketRole role)
    {
        if (condition.AutoRemoveType is AutoRemoveType.None) yield break;

        DateTimeOffset aWeekAgo = DateTimeOffset.UtcNow - TimeSpan.FromDays(7);

        foreach (SocketGuildUser user in role.Members)
        {
            if (user.JoinedAt < aWeekAgo) continue; // Ignore members who have been on the server for longer than a week
            
            if (!removableMembers.Any(member => member.UserId == user.Id && member.GuildId == condition.Guild.Id && member.RoleId == role.Id))
            {
                removableMembers.Add(new RemoveableMember(user.Id, condition.Guild.Id, condition.TargetRoleId, DateTimeOffset.UtcNow));
                await Logger.LogInformation($"User with id: {user.Id} marked as removable.", LogMessageSource);
                continue;
            }

            if (!await RemoveUser(user, condition)) continue;
            yield return user;
        }
    }

    private static async Task<bool> RemoveUser(SocketGuildUser user, Role_AutoRemovalCondition condition)
    {
        try
        {
            switch (condition.AutoRemoveType)
            {
                case AutoRemoveType.None: return true;
                case AutoRemoveType.Kick:
                    await user.KickAsync("Kicked due to picking a role set to be automatically kicked from the server. Check /settings autoremove manage to edit settings.");
                    await Logger.LogInformation($"User with id: {user.Id} was kicked from guild with id {condition.Guild.Id}.", LogMessageSource);
                    return true;

                case AutoRemoveType.Ban:
                    await user.BanAsync(0, "Banned due to picking a role set to be automatically banned from the server. Check /settings autoremove manage to edit settings.");
                    await Logger.LogInformation($"User with id: {user.Id} was banned from guild with id {condition.Guild.Id}.", LogMessageSource);
                    return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            await Logger.LogError(ex, "Could not remove user.", LogMessageSource);
            if (!await CanPostInGuild(user.Guild.Id)) return false;

            SocketApplicationCommand manageCommand = await CommandService.GetCommandWithName(COMMAND_NAME_SETTINGS);
            string manageCommandMention = manageCommand.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE);

            string message = $"An error occured when trying to remove the user {user.Mention} from the server. " +
                $"The removal was initiated based on the AutoRemove settings found in {manageCommandMention}.\n" +
                $"Please check if the bot has the required permissions in order to remove the specified user.";

            await GuildSettingsService.AppendLogMessageForGuild(user.Guild.Id, message);
            return false;
        }
    }

    private static async Task LogStartConditionCheck(Role_AutoRemovalCondition condition)
    {
        StringBuilder builder = new();
        builder.Append($"Checking active {nameof(Role_AutoRemovalCondition)} of guild with id: ");
        builder.Append(condition.Guild.Id);
        builder.Append($" for role with id: ");
        builder.Append(condition.TargetRoleId);
        builder.Append($", {nameof(Role_AutoRemovalCondition.AutoRemoveType)} is set to ");
        builder.Append(condition.AutoRemoveType);
        builder.Append('.');

        await Logger.LogInformation(builder.ToString(), LogMessageSource);
    }

    /// <summary>
    ///     Logs the state and tries to inform the affected guild.
    /// </summary>
    private static async Task HandleForumTagNotFound(AutoRemovalForumTag tag, string channelMention)
    {
        await Logger.LogWarning($"Forum tag with Id {tag.ForumTagId} is no longer present or can't be found in {channelMention}.", LogMessageSource);

        ulong guildId = tag.Guild.Id;
        if (!await CanPostInGuild(guildId)) return;

        string message = $"A forum tag marked to be used when making posts about removing a user with the id {tag.ForumTagId}, couldn't be found while trying to make a forum post." +
            $"You can use {CommandService.GetCommandWithName(SUB_COMMAND_NAME_AUTO_REMOVE_LOGGING)} to edit the entry.";
        await GuildSettingsService.AppendLogMessageForGuild(guildId, message);
    }

    /// <summary>
    ///     Logs the state and tries to inform the affected guild.
    /// </summary>
    private static async Task HandleRoleNotFound(Role_AutoRemovalCondition condition)
    {
        await Logger.LogWarning($"Role with Id {condition.TargetRoleId} is no longer present.", LogMessageSource);

        ulong guildId = condition.Guild.Id;
        if (!await CanPostInGuild(guildId)) return;

        string message = $"An auto removal condition for a role with the id {condition.TargetRoleId}, which is not present on the server, is active." +
            $"You can use {CommandService.GetCommandWithName(SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE)} to remove the entry.";
        await GuildSettingsService.AppendLogMessageForGuild(guildId, message);
    }

    /// <summary>
    ///     Logs the state and tries to inform the affected guild.
    /// </summary>
    private static async Task HandleLoggingChannelInvalid(AutoRemovalSettings settings)
    {
        await Logger.LogWarning($"The autoremoval logging settings for the guild with Id: {settings.Guild.Id} are set to {settings.LoggingType}, " +
            $"but the channel with Id: {settings.AutoRemoveLoggingChannel} couldn't be found or isn't the correct channel type.", LogMessageSource);

        ulong guildId = settings.Guild.Id;
        if (!await CanPostInGuild(guildId)) return;

        string message = $"The auto removal logging settings are invalid and logs regarding the removal of users can not be posted which is not present on the server, is active." +
            $"You can use {CommandService.GetCommandWithName(SUB_COMMAND_NAME_AUTO_REMOVE_LOGGING)} to edit the entry.";
        await GuildSettingsService.AppendLogMessageForGuild(guildId, message);
    }

    private static async Task<bool> CanPostInGuild(ulong guildId)
    {
        (bool canPost, string reason) = await GuildSettingsService.CanPostLogMessages(guildId);
        if (!canPost)
        {
            await Logger.LogWarning($"Guild with Id {guildId} can not be informed because of reason: \"{reason}\".", LogMessageSource);
            return false;
        }

        return true;
    }

    private record RemoveableMember(ulong UserId, ulong GuildId, ulong RoleId, DateTimeOffset Timestamp);
}
