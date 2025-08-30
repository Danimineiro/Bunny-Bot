using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Text;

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

    private static async Task<RestAuditLogEntry?> TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType action, SocketGuild guild, DateTimeOffset? aroundTime = null)
    {
        IReadOnlyCollection<RestAuditLogEntry> auditLogEntries = await guild.GetAuditLogsAsync(1, actionType: action).FirstAsync();
        RestAuditLogEntry entry = auditLogEntries.First();

        // Impose a reasonable time frame in which the audit log should have been created
        if (aroundTime is DateTimeOffset && aroundTime - entry.CreatedAt <= TimeSpan.FromMinutes(2))
        {
            return entry;
        }

        // Impose a reasonable time frame in which the audit log should have been created
        if (DateTime.UtcNow - entry.CreatedAt <= TimeSpan.FromMinutes(2))
        {
            return entry;
        }

        return null;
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
        DateTimeOffset entryTime = DateTimeOffset.UtcNow;

        // We can't do anything if the channels dont exist..
        if (channelArguments.Value is not SocketGuildChannel channel) return;

        SocketGuild guild = channel.Guild;
        ulong guildId = guild.Id;

        AuditingSettings settings = await GetGuildAuditingSettings(guildId);
        await settings.CanLog(guild, OnLogChannelResolve, onCanLog: async loggingChannel =>
        {
            RestAuditLogEntry? restAuditLogEntry = await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.MessageDeleted, guild);

            if (!await CheckAuditLogEntry(loggingChannel, guild, restAuditLogEntry)) return;

            // If checkAuditLogEntry is successful, restAuditLogEntry can't be null
            if (restAuditLogEntry!.Data is not MessageDeleteAuditLogData data)
            {
                await Logger.LogWarning($"Tried to log a message deletion, but the audit log data returned was not of type {nameof(MessageDeleteAuditLogData)}.", "DeletionLogger");
                return;
            }

            IUser? originalAuthor = data.Target;
            IUser messageRemover = restAuditLogEntry.User;

            // If a user deletes their own message, it does not create an audit log entry
            // But if an audit log entry exists, that deletes a message, then, if the message was cached, we can check if the deletes messages author matches the audit log
            // If it doesn't, we assume the author deleted their own message, and that the audit log entry is unrelated.
            if (messageArguments.HasValue)
            {
                if (messageArguments.Value.Author.Id != data.Target.Id)
                {
                    messageRemover = originalAuthor = messageArguments.Value.Author;
                }
            }

            string messageContent = GetOriginalMessageContent(messageArguments);
            string channelMention = channel.GetChannelMention();

            EmbedBuilder embedBuilder = new()
            {
                Author = new EmbedAuthorBuilder()
                {
                    Name = messageRemover.Username,
                    IconUrl = messageRemover.GetDisplayAvatarUrl()
                },
                Color = Color.DarkRed,
                Title = $":x: {messageRemover.Username} deleted a message in {channelMention}",
                Timestamp = DateTime.Now
            };

            embedBuilder.AddField("Original author:", $"{originalAuthor?.Mention ?? "Deleted User"}", inline: true);
            embedBuilder.AddField("Deleted by:", $"{messageRemover.Mention}", inline: true);
            embedBuilder.AddField("Content:", $"```{messageContent}```");

            if (messageArguments.Value?.Attachments.Count > 0)
            {
                embedBuilder.AddField("Number of Attachments:", messageArguments.Value.Attachments.Count, true);

                // Max field count of 25, but you can only add up to 10 attachments, so this should be fine
                foreach (IAttachment attachment in messageArguments.Value.Attachments)
                {
                    embedBuilder.AddField("Url:", attachment.Url, true);
                }
            }

            await loggingChannel.SendMessageAsync(embed: embedBuilder.Build());
            await loggingChannel.SendMessageAsync("-# The deleted by field can't be definitively determined. Check the audit log if you are unsure.");
        });
    }

    private async Task<bool> CheckAuditLogEntry(IMessageChannel loggingChannel, SocketGuild guild, [NotNullIfNotNull(nameof(restAuditLogEntry))] RestAuditLogEntry? restAuditLogEntry)
    {
        if (restAuditLogEntry == null)
        {
            if (!guild.CurrentUser.GuildPermissions.ViewAuditLog)
            {
                await Logger.LogWarning($"Tried to log a message deletion, but the bot didn't have permission to read the audit log.", "DeletionLogger");
                await loggingChannel.SendMessageAsync("This bot tried to log a deleted Message, but it is missing the necessary permissions to read the audit log.");
                return false;
            }

            const string Message = "Tried to log a message deletion, but couldn't find an audit log entry, the message was likely not cached due to its age and deleted by the user who wrote it.";
            await Logger.LogWarning(Message, "DeletionLogger");
            await loggingChannel.SendMessageAsync(Message);

            return false;
        }

        return true;
    }

    private static string GetOriginalMessageContent(Cacheable<IMessage, ulong> messageArguments)
    {
        string messageContent = messageArguments.Value?.Content ?? oldMSG;
        messageContent = messageContent.Replace('`', ' ');

        if (messageContent == string.Empty)
        {
            messageContent = "The deleted message was empty, it may have been populated with embeds.";
        }

        return messageContent;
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
            string channelMention = channel.GetChannelMention();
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
                Title = $":pencil: {message.Author.GlobalName} edited a message in {channelMention}",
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

            IUser? user = (await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.ThreadDelete, guild))?.User;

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
        await settings.CanLog(guild, OnLogChannelResolve, onCanLog: async loggingChannel =>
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
            IUser? admin = (await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.Ban, guild))?.User;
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
