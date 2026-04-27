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

        IAsyncEnumerable<Role_AutoRemovalCondition> activeConditions = DbContext.Role_AutoRemovalConditions
            .Where(entry => enabledGuilds.Contains(entry.Guild))
            .Where(entry => entry.Enabled)
            .AsAsyncEnumerable();

        await foreach (Role_AutoRemovalCondition condition in activeConditions)
        {
            await LogStartConditionCheck(condition);

            if (SocketClient.GetGuild(condition.Guild.Id) is not SocketGuild guild)
            {
                await Logger.LogWarning($"Guild with Id: {condition.Guild.Id} could not be found.", LogMessageSource);
                continue;
            }

            if (guild.GetRole(condition.TargetRoleId) is not SocketRole role)
            {
                await HandleRoleNotFound(condition);
                continue;
            }

            await HandeRemoval(condition, role);
        }
    }

    private static async Task HandeRemoval(Role_AutoRemovalCondition condition, SocketRole role)
    {
        if (condition.AutoRemoveType is AutoRemoveType.None) return;

        DateTimeOffset aWeekAgo = DateTimeOffset.UtcNow - TimeSpan.FromDays(7);

        foreach (SocketGuildUser user in role.Members)
        {
            if (user.JoinedAt > aWeekAgo) continue; // Ignore members who have been on the server for longer than a week
            
            if (!removableMembers.Any(member => member.userId == user.Id && member.guildId == condition.Guild.Id && member.roleId == role.Id))
            {
                removableMembers.Add(new RemoveableMember(user.Id, condition.Guild.Id, condition.TargetRoleId, DateTimeOffset.UtcNow));
                await Logger.LogInformation($"User with id: {user.Id} marked as removable.", LogMessageSource);
                continue;
            }

            await RemoveUser(user, condition);
        }
    }

    private static async Task RemoveUser(SocketGuildUser user, Role_AutoRemovalCondition condition)
    {
        try
        {
            switch (condition.AutoRemoveType)
            {
                case AutoRemoveType.None: return;
                case AutoRemoveType.Kick:
                    await user.KickAsync("Kicked due to picking a role set to be automatically kicked from the server. Check /settings autoremove manage to edit settings.");
                    await Logger.LogInformation($"User with id: {user.Id} was kicked from guild with id {condition.Guild.Id}.", LogMessageSource);
                    break;

                case AutoRemoveType.Ban:
                    await user.BanAsync(0, "Banned due to picking a role set to be automatically banned from the server. Check /settings autoremove manage to edit settings.");
                    await Logger.LogInformation($"User with id: {user.Id} was banned from guild with id {condition.Guild.Id}.", LogMessageSource);
                    break;
            }
        }
        catch (Exception ex)
        {
            await Logger.LogError(ex, "Could not remove user.", LogMessageSource);
            if (!await CanPostInGuild(user.Guild.Id)) return;

            SocketApplicationCommand manageCommand = await CommandService.GetCommandWithName(COMMAND_NAME_SETTINGS);
            string manageCommandMention = manageCommand.GetMention(SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE);

            string message = $"An error occured when trying to remove the user {user.Mention} from the server. " +
                $"The removal was initiated based on the AutoRemove settings found in {manageCommandMention}.\n" +
                $"Please check if the bot has the required permissions in order to remove the specified user.";

            await GuildSettingsService.AppendLogMessageForGuild(user.Guild.Id, message);
        }
    }

    private static async Task LogStartConditionCheck(Role_AutoRemovalCondition condition)
    {
        StringBuilder builder = new();
        builder.Append($"Checking active {nameof(Role_AutoRemovalCondition)} of guild with id ");
        builder.Append(condition.Guild.Id);
        builder.Append($", {nameof(Role_AutoRemovalCondition.AutoRemoveType)} is set to ");
        builder.Append(condition.AutoRemoveType);
        builder.Append('.');

        await Logger.LogInformation(builder.ToString(), LogMessageSource);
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
            $"You can uses {CommandService.GetCommandWithName(SUB_COMMAND_NAME_AUTO_REMOVE_MANAGE)} to remove the entry.";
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

    private record RemoveableMember(ulong userId, ulong guildId, ulong roleId, DateTimeOffset timestamp);
}
