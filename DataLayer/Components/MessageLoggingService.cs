using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;

namespace DataLayer.Components;
public class MessageLoggingService(DiscordDbContext dbContext, IGuildSettingsService guildSettingsService, IDiscordClientLogger logger, IDBDiscordGuildService guildService) : IMessageLoggingService
{
    private async Task<AuditingSettings> GetGuildAuditingSettings(ulong guildId)
    {
        if (await DbContext.GuildAuditSettings.FirstOrDefaultAsync(settings => settings.Guild.Id == guildId) is AuditingSettings settings) return settings;

        DiscordGuild guild = await GuildService.GetGuild(guildId);
        AuditingSettings newSettings = new() { Guild = guild };
        DbContext.Add(newSettings);

        await DbContext.SaveChangesAsync();
        return newSettings;
    }

    private DiscordDbContext DbContext { get; } = dbContext;
    private IDBDiscordGuildService GuildService { get; } = guildService;
    private IDiscordClientLogger Logger { get; } = logger;
    private IGuildSettingsService GuildSettingsService { get; } = guildSettingsService;

    #region Utilities
    public async Task ChangeAuditingSettings(ulong guildId, Action<AuditingSettings> changeContext)
    {

        changeContext(await GetGuildAuditingSettings(guildId));

        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"Saved audit settings for guild with Id: {guildId}.", "MessageLoggingSettings");
    }

    private async Task<KeyValuePair<bool, IUser?>> TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType action, SocketGuild guild, IUser? defaultResponsible = null)
    {
        IReadOnlyCollection<RestAuditLogEntry> auditLogEntries = await guild.GetAuditLogsAsync(1, actionType: ActionType.ThreadDelete).FirstAsync();
        RestAuditLogEntry entry = auditLogEntries.First();
        if (DateTime.UtcNow - entry.CreatedAt <= TimeSpan.FromMinutes(2))
        {
            return new KeyValuePair<bool, IUser?>(true, entry.User);
        }
        return new KeyValuePair<bool, IUser?>(false, defaultResponsible);
    }

    public async Task OnLogChannelResolve(bool shouldBeLogging, SocketGuild guild, IChannel? logChannel)
    {
        if (shouldBeLogging)
        {

            if (logChannel == null)
            {
                await GuildSettingsService.AppendLogMessageForGuild(guild.Id, $"The defined logging channel for Guild {guild.Id} does not exist!");
                return;
            }
            if (logChannel is not IMessageChannel)
            {

                await GuildSettingsService.AppendLogMessageForGuild(guild.Id, $"The defined logging channel for Guild {guild.Id} is not a IMessageChannel, or something else has gone wrong in our logging!");
            }
        }
    }

    #endregion

    #region Message logs

    const string oldMSG = "Message not in cache (too old!)";
    public async Task MessageDeleted(Cacheable<IMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        // We can't do anything if the channels dont exist..
        if (channelArguments.Value is not SocketGuildChannel channel) return;

        SocketGuild guild = channel.Guild;
        ulong gID = guild.Id;
        AuditingSettings settings = await GetGuildAuditingSettings(gID);
        await settings.CanLog(guild, OnLogChannelResolve, onCanLog: async (IMessageChannel loggingChannel) =>
        {
            IUser? originalAuthor = messageArguments.Value?.Author ?? null;

            KeyValuePair<bool, IUser?> auditSearch = await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.ThreadDelete, guild, originalAuthor);
            IUser? user = auditSearch.Value;
            string messageContent = messageArguments.Value?.Content ?? oldMSG;
            messageContent = messageContent.Replace('`', ' ');

            if (messageContent == string.Empty)
            {
                messageContent = "The deleted message was empty, it may have been populated with embeds.";
            }

            string name = user?.GlobalName ?? "Unknown";
            string channelName = $"#{channel.Name}";
            if (messageArguments.Value != null)
            {
                channelName = $"https://discord.com/channels/{gID}/{channel.Id}";
            }
            EmbedBuilder embedBuilder = new()
            {
                Author = new EmbedAuthorBuilder()
                {
                    Name = originalAuthor?.GlobalName ?? (user?.GlobalName != null ? ($"Deleted by admin {name}") : "Unknown") ?? "Unknown",
                    IconUrl = originalAuthor?.GetDisplayAvatarUrl() ?? user?.GetDisplayAvatarUrl() ?? string.Empty
                },
                Color = Color.DarkRed,
                Title = $":x: {name} deleted a message in {channelName}",
                Timestamp = DateTime.Now
            };

            embedBuilder.AddField("Original author:", $"{originalAuthor?.Mention ?? "Unknown user"}", inline: true);
            embedBuilder.AddField("Deleted by:", $"{user?.Mention ?? "Unknown user"}", inline: true);
            embedBuilder.AddField("Content", $"```{messageContent}```");
            if (messageArguments.Value != null && messageArguments.Value.Attachments.Count > 0)
            {

                embedBuilder.AddField("Attachments:", messageArguments.Value.Attachments.Count, true);
                foreach (IAttachment attachment in messageArguments.Value.Attachments)
                {
                    embedBuilder.AddField("Url", attachment.Url, true);
                }
            }
            await loggingChannel.SendMessageAsync(embed: embedBuilder.Build());
        });
    }

    public async Task MessageEdited(Cacheable<IMessage, ulong> messageArguments, SocketMessage message, ISocketMessageChannel channel)
    {
        // We can't do anything if the channels dont exist..
        if (channel is not SocketGuildChannel guildChannel) return;
        SocketGuild guild = guildChannel.Guild;
        ulong gID = guild.Id;

        AuditingSettings settings = await GetGuildAuditingSettings(gID);

        await settings.CanLog(guild, OnLogChannelResolve, onCanLog: async loggingChannel =>
        {
            // Creating threads and pinning messages counts as editing them
            // If the content is the same, do nothing
            if (messageArguments.Value?.Content == message.Content) return;
            if (!HasValidEditedTimestamp(message, out DateTimeOffset? editedTimestamp)) return;
            
            string messageURL = message.GetJumpUrl();
            string channelURL = $"https://discord.com/channels/{gID}/{channel.Id}";
            string messageContent = messageArguments.Value?.Content ?? oldMSG;
            messageContent = messageContent.Replace("`", "");
            EmbedBuilder embedBuilder = new()
            {
                Author = new EmbedAuthorBuilder()
                {
                    Name = message.Author.GlobalName,
                    IconUrl = message.Author.GetDisplayAvatarUrl(),
                    Url = $"https://discord.com/channels/@me/{message.Author.Id}"
                },
                Color = Color.Gold,
                Title = $":pencil: {message.Author.GlobalName} edited a message in {channelURL}",
                Description = $"[Jump to message]({messageURL})",
                Timestamp = editedTimestamp
            };

            embedBuilder.AddField("Original", $"```{messageContent}```");
            embedBuilder.AddField("New", $"```{message.Content.Replace('`', ' ')}```");
            embedBuilder.AddField("Author:", $"{message.Author.Mention}");

            await loggingChannel.SendMessageAsync(embed: embedBuilder.Build());
        });
    }

    private static bool HasValidEditedTimestamp(SocketMessage message, [NotNullWhen(true)] out DateTimeOffset? editedTimestamp)
    {
        if (message.EditedTimestamp is not DateTimeOffset timestamp)
        {
            editedTimestamp = null;
            return false;
        }

        editedTimestamp = timestamp;
        return true;
    }
    #endregion

    #region Threads / Forums
    public async Task ThreadDeleted(Cacheable<SocketThreadChannel, ulong> deletedThreadCache)
    {
        //We cant log in this context;
        if (deletedThreadCache.Value == null) return;
        SocketGuildChannel channel = deletedThreadCache.Value.ParentChannel;
        SocketGuild guild = channel.Guild;
        ulong gID = guild.Id;
        AuditingSettings settings = await GetGuildAuditingSettings(gID);
        await settings.CanLog(guild, OnLogChannelResolve, onCanLog: async (IMessageChannel loggingChannel) =>
        {
            SocketThreadUser? originalAuthor = deletedThreadCache.Value.Owner;

            KeyValuePair<bool, IUser?> auditSearch = await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.ThreadDelete, guild, originalAuthor);
            IUser? user = auditSearch.Value;

            string threadName = deletedThreadCache.Value.Name;
            string name = user?.GlobalName ?? "Unknown";
            EmbedBuilder embedBuilder = new()
            {
                Author = new EmbedAuthorBuilder()
                {
                    Name = originalAuthor?.GlobalName ?? (user?.GlobalName != null ? ($"Deleted by admin {name}") : "Unknown") ?? "Unknown",
                    IconUrl = originalAuthor?.GetDisplayAvatarUrl() ?? user?.GetDisplayAvatarUrl() ?? string.Empty
                },
                Color = Color.DarkRed,
                Title = $"{name} deleted a thread named {threadName}",
                Timestamp = DateTime.Now
            };

            embedBuilder.AddField("Thread created by:", $"{originalAuthor?.Mention ?? "Unknown user"}", inline: true);
            embedBuilder.AddField("Thread deleted by:", $"{user?.Mention ?? "Unknown user"}", inline: true);
            embedBuilder.AddField("Parent channel: ", $"https://discord.com/channels/{gID}/{channel.Id}", inline: true);
            await loggingChannel.SendMessageAsync(embed: embedBuilder.Build());
        });


    }

    #endregion

    #region User logs
    public async Task UserLeft(SocketGuild guild, SocketUser user)
    {
        ulong gID = guild.Id;
        AuditingSettings settings = await GetGuildAuditingSettings(gID);
        await settings.CanLog(guild, OnLogChannelResolve, onCanLog: async (IMessageChannel loggingChannel) =>
       {
           EmbedBuilder embedBuilder = new()
           {
               Author = new EmbedAuthorBuilder()
               {
                   Name = user.GlobalName,
                   IconUrl = user.GetDefaultAvatarUrl()
               },
               Color = Color.DarkOrange,
               Title = $"{user.GlobalName} has left {guild.Name}",
               Timestamp = DateTime.Now
           };
           embedBuilder.AddField("User:", user.Mention);
           await loggingChannel.SendMessageAsync(embed: embedBuilder.Build());
       });


    }

    public async Task UserBanned(SocketGuild guild, SocketUser user)
    {
        ulong gID = guild.Id;
        AuditingSettings settings = await GetGuildAuditingSettings(gID);
        await settings.CanLog(guild, OnLogChannelResolve, onCanLog: async (IMessageChannel loggingChannel) =>
        {
            KeyValuePair<bool, IUser?> auditSearch = await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.Ban, guild);
            IUser? admin = auditSearch.Value;
            EmbedBuilder embedBuilder = new()
            {
                Author = new EmbedAuthorBuilder()
                {
                    Name = user.GlobalName,
                    IconUrl = user.GetDefaultAvatarUrl()
                },
                Color = Color.DarkRed,
                Title = $"{user.GlobalName} was banned from {guild.Name}",
                Timestamp = DateTime.Now
            };
            embedBuilder.AddField("User:", user.Mention);
            embedBuilder.AddField("Banned by:", admin?.Mention ?? "Unknown admin.");
            await loggingChannel.SendMessageAsync(embed: embedBuilder.Build());
        });

    }
    #endregion
}
