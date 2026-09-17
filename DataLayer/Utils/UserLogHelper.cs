using DataLayer.Components.Services.Commands;
using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Model.Guilds.UserLogs;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace DataLayer.Utils;

public static class UserLogHelper
{
    public static string CreateUserLogEntryMessage(SocketGuildUser user, Func<StringBuilder, StringBuilder> actionTakenBuilder, Func<StringBuilder, StringBuilder> reasonbuilder)
    {
        StringBuilder builder = new StringBuilder()
            .Append("**User:** ")
            .AppendLine(user.Mention)
            .Append("**Date:** ")
            .AppendLine(DateTime.UtcNow.ToDiscordString(TimeFormat.ShortDate))
            .Append("**Actions Taken:** ");

        actionTakenBuilder(builder).Append("**Reason: **");
        return reasonbuilder(builder).ToString();
    }

    public static async Task<ScanResults> ScanForumChannelAndCreateGuildUserRestrictionLogEntries(DiscordSocketClient client, DiscordDbContext context, SocketForumChannel forumChannel)
    {
        ScanResults results = new();
        ulong guildId = forumChannel.Guild.Id;

        AutoRemovalForumTag[] banTags = await context.AutoRemovalForumTags.Where(tag => tag.Guild.Id == guildId && tag.RemovalType == AccessRestriction.Banned).ToArrayAsync();
        AutoRemovalForumTag[] kickTags = await context.AutoRemovalForumTags.Where(tag => tag.Guild.Id == guildId && tag.RemovalType == AccessRestriction.Kicked).ToArrayAsync();

        if (banTags.Length == 0) throw new UserErrorException("There are no forum tags set that can be used to identify a banned user.", "Please set one or more tags using `/settings auto_remove logging`.");
        if (kickTags.Length == 0) throw new UserErrorException("There are no forum tags set that can be used to identify a kicked user.", "Please set one or more tags using `/settings auto_remove logging`.");

        await foreach (RestThreadChannel channel in forumChannel.GetRestThreadsAsync().ConfigureAwait(false))
        {
            DateTimeOffset timestamp = channel.CreatedAt;

            if (await TryFindUserId(channel.Name, client) is not IUser user)
            {
                results.ErrorMessages.Add($"Couldn't parse the UserId from post name of {channel.Mention}.");
                continue;
            }

            if (await channel.GetMessagesAsync(0, Direction.After, 1).SelectMany(static collection => collection).SingleOrDefaultAsync().ConfigureAwait(false) is not RestMessage message)
            {
                results.ErrorMessages.Add($"Couldn't find any message in post: {channel.Mention}.");
                continue;
            }

            bool hasBannedTag = banTags.Any(tag => channel.AppliedTags.Contains(tag.ForumTagId));
            bool hasKickedTag = kickTags.Any(tag => channel.AppliedTags.Contains(tag.ForumTagId));

            if (!hasBannedTag && !hasKickedTag)
            {
                results.WarningMessages.Add($"[{user.Username}]({message.GetJumpUrl()}) has neither a tag for banned or kicked users and was ignored.");
                continue;
            }

            if (hasBannedTag && hasKickedTag)
            {
                results.WarningMessages.Add($"[{user.Username}]({message.GetJumpUrl()}) has both a tag for banned or kicked users. Please make the users status determinable.");
                continue;
            }

            ulong messageId = message.Id;
            if (await context.GuildMessages.AnyAsync(message => message.Id == messageId))
            {
                results.InfoMessages.Add($"[{user.Username}]({message.GetJumpUrl()}) is already registered and was ignored.");
                continue;
            }

            await DiscordDbContext.DbContextSemaphore.WaitAsync();

            try
            {
                DiscordGuild guild = await context.DiscordGuilds.SingleAsync(guild => guild.Id == guildId);
                GuildUserInformation userInformation = await context.GetOrCreateGuildUserInformation(user.Id, guildId);
                GuildChannel? guildChannel = await context.TryGetGuildChannel(guildId, channel.Id);
                GuildMessage? guildMessage = await context.GuildMessages.SingleOrDefaultAsync(message => message.Id == messageId);

                guildChannel ??= await context.CreateGuildChannel(guildId, channel.Id, channel.ChannelType);
                guildMessage ??= new(messageId) { Channel = guildChannel };

                userInformation.UserLogChannel = guildChannel;

                AccessRestriction restriction = (hasBannedTag, hasKickedTag) switch
                {
                    { hasBannedTag: true } => AccessRestriction.Banned,
                    { hasKickedTag: true } => AccessRestriction.Kicked,
                    _ => AccessRestriction.Unrestricted
                };

                GuildUserRestrictionLogEntry entry = new()
                {
                    CurrentDisplayName = user.Username,
                    Guild = guild,
                    Message = guildMessage,
                    TimeStamp = message.CreatedAt,
                    User = userInformation.User,
                    Restriction = restriction
                };

                context.Add(entry);
                await context.SaveChangesAsync();

                results.SuccessMessages.Add($"[{user.Username}]({message.GetJumpUrl()}) was successfully added. Their status is {restriction}.");
            }
            finally
            {
                DiscordDbContext.DbContextSemaphore.Release();
            }
        }

        return results;
    }

    private static async Task<IUser?> TryFindUserId(string topic, DiscordSocketClient client)
    {
        foreach (string split in topic.Split(" - "))
        {
            ReadOnlySpan<char> part = split.Trim();

            if (!ulong.TryParse(part, out ulong localUserId)) continue;
            if (await client.GetUserAsync(localUserId) is not IUser user) continue;

            return user;
        }

        return null;
    }

    public class ScanResults
    {
        public List<string> ErrorMessages { get; } = [];
        public List<string> WarningMessages { get; } = [];
        public List<string> SuccessMessages { get; } = [];
        public List<string> InfoMessages { get; } = [];
    }
}
