using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;

namespace DataLayer.Components;
public class MessageLoggingService(DiscordDbContext dbContext, IGuildSettingsService guildSettingsService, IDiscordClientLogger logger, IDBDiscordGuildService guildService, IDiscordAuditLogService auditLogService) : IMessageLoggingService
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
    private IDiscordAuditLogService AuditLogService { get; } = auditLogService;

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
        if (DateTimeOffset.UtcNow - entry.CreatedAt <= TimeSpan.FromMinutes(2))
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

        if (!GuildService.GuildIsInitialized(guildId)) return;

        AuditingSettings settings = await GetGuildAuditingSettings(guildId);
        await settings.CanLog(guild, OnLogChannelResolve, onCanLog: async loggingChannel =>
        {
            try
            {
                if (!guild.CurrentUser.GuildPermissions.ViewAuditLog)
                {
                    await Logger.LogWarning($"Tried to log a message deletion, but the bot didn't have permission to read the audit log.", "DeletionLogger");
                    await loggingChannel.SendMessageAsync("This bot tried to log a deleted Message, but it is missing the necessary permissions to read the audit log.");
                    return;
                }

                DiscordAuditLog? auditLog = await AuditLogService.FindLastAuditLog(ActionType.MessageDeleted, guild);
                MessageDeletedAuditLogProcessedData? auditLogData = auditLog == null ? null : await AuditLogService.GetMessageDeletedData(auditLog);

                if (!TryGetArgumentsForMessageDeleted(messageArguments.Value, auditLog, auditLogData, out ulong authorId, out ulong messageRemoverId))
                {
                    const string Message = "Tried to log a message deletion, but couldn't find an audit log entry because it was deleted by its author, and the message was likely not cached due to its age.";
                    await Logger.LogWarning(Message, "DeletionLogger");
                    await loggingChannel.SendMessageAsync(Message);

                    return;
                }

                SocketGuildUser? originalAuthor = guild.GetUser(authorId);
                SocketGuildUser? messageRemover = guild.GetUser(messageRemoverId);

                string messageContent = GetOriginalMessageContent(messageArguments);
                string channelMention = channel.GetChannelMention();

                string messageRemoverUserName = messageRemover?.Username ?? "Unknown User";

                EmbedBuilder embedBuilder = CreateEmbedBuilderForDeletedMessage(messageRemover, channelMention, messageRemoverUserName);

                embedBuilder.AddField("Original author:", $"{originalAuthor?.Mention ?? "Unknown User"}", inline: true);
                embedBuilder.AddField("Deleted by:", $"{messageRemover?.Mention ?? "Unknown User"}", inline: true);
                AddMessageContentToEmbed(embedBuilder, "Content:", messageContent);

                if (messageArguments.Value?.Attachments.Count > 0)
                {
                    embedBuilder.AddField("Number of Attachments:", messageArguments.Value.Attachments.Count, true);

                    // Max field count of 25, but you can only add up to 10 attachments, so this should be fine
                    foreach (IAttachment attachment in messageArguments.Value.Attachments)
                    {
                        embedBuilder.AddField("Url:", attachment.Url, true);
                    }
                }

                IEnumerable<EmbedBuilder> builders = embedBuilder.SplitEmbedBuilderIfTooLong(() => CreateEmbedBuilderForDeletedMessage(messageRemover, channelMention, messageRemoverUserName));
                foreach (EmbedBuilder builder in builders)
                {
                    await loggingChannel.SendMessageAsync(embed: builder.Build());
                }

                if (auditLogData == null) return;

                auditLogData.LoggingProcessedForMessageCount++;
                await DbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                await loggingChannel.SendMessageAsync("Something went wrong when attempting to create a message regarding a deleted message.\n" +
                    "Please contact the developers about this issue.");
                await Logger.LogError(ex, "Something went wrong when attempting to create a message regarding a deleted message.", "DeletionLogger");
            }
        });
    }

    private static EmbedBuilder CreateEmbedBuilderForDeletedMessage(SocketGuildUser? messageRemover, string channelMention, string messageRemoverUserName)
    {
        return new()
        {
            Author = new EmbedAuthorBuilder()
            {
                Name = messageRemoverUserName,
                IconUrl = messageRemover?.GetDisplayAvatarUrl() ?? string.Empty
            },
            Color = Color.DarkRed,
            Title = $":x: {messageRemoverUserName} deleted a message in {channelMention}",
            Timestamp = DateTime.Now
        };
    }

    private static bool TryGetArgumentsForMessageDeleted(IMessage? message, DiscordAuditLog? auditLog, MessageDeletedAuditLogProcessedData? auditLogData, out ulong author, out ulong messageRemover)
    {
        bool isAuditLogDataUnprocessed = auditLog != null && auditLogData != null && auditLogData.MessageCount > auditLogData.LoggingProcessedForMessageCount;

        if (message != null)
        {
            // Assume by default, that the message was removed by the user themselves
            messageRemover = author = message.Author.Id;

            // If a matching audit log exists, use it to determine the deleting user
            if (isAuditLogDataUnprocessed && auditLogData!.Target.Id == message.Author.Id)
            {
                messageRemover = auditLog!.User.Id;
            }

            return true;
        }

        // Figure out target and user even if the message wasn't cached, but an audit log entry is present
        if (isAuditLogDataUnprocessed)
        {
            messageRemover = auditLog!.User.Id;
            author = auditLogData!.Target.Id;
            return true;
        }

        // We can't figure out who wrote or deleted the message here because we didn't have it cached, nor was an audit log created
        messageRemover = default;
        author = default;
        return false;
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
        ulong guildId = guild.Id;

        if (!GuildService.GuildIsInitialized(guildId)) return;

        AuditingSettings settings = await GetGuildAuditingSettings(guildId);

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
            EmbedBuilder embedBuilder = CreateEmbedBuilderForEditedMessage(message, channelMention, editedTimestamp.Value);

            AddMessageContentToEmbed(embedBuilder, "Original", messageContent);
            AddMessageContentToEmbed(embedBuilder, "New", message.Content.Replace('`', ' '));
            embedBuilder.AddField("Author:", $"{message.Author.Mention}");

            IEnumerable<EmbedBuilder> builders = embedBuilder.SplitEmbedBuilderIfTooLong(() => CreateEmbedBuilderForEditedMessage(message, channelMention, editedTimestamp.Value));

            foreach (EmbedBuilder item in builders)
            {
                await loggingChannel.SendMessageAsync(embed: item.Build());
            }
        });
    }

    private static EmbedBuilder CreateEmbedBuilderForEditedMessage(SocketMessage message, string channelMention, DateTimeOffset editedTimestamp) => new()
    {
        Author = new()
        {
            Name = message.Author.GlobalName,
            IconUrl = message.Author.GetDisplayAvatarUrl(),
            Url = $"https://discord.com/channels/@me/{message.Author.Id}"
        },
        Color = Color.Gold,
        Title = $":pencil: {message.Author.GlobalName} edited a message in {channelMention}",
        Description = $"[Jump to message]({message.GetJumpUrl()})",
        Timestamp = editedTimestamp
    };

    private static void AddMessageContentToEmbed(EmbedBuilder embedBuilder, string fieldName, ReadOnlySpan<char> content)
    {
        const int codeblockCharLength = 6;
        const int maxFieldLength = EmbedFieldBuilder.MaxFieldValueLength - codeblockCharLength;

        if (content.Length < maxFieldLength)
        {
            embedBuilder.AddField(fieldName, $"```{content}```");
            return;
        }

        int iteration = 0;
        do
        {
            embedBuilder.AddField($"{fieldName} [{++iteration}]", $"```{content[0..maxFieldLength]}```");
            content = content[maxFieldLength..];
        } while (content.Length > maxFieldLength);

        embedBuilder.AddField($"{fieldName} [{++iteration}]", $"```{content}```");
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
        ulong guildId = guild.Id;

        if (!GuildService.GuildIsInitialized(guildId)) return;

        AuditingSettings settings = await GetGuildAuditingSettings(guildId);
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
            embedBuilder.AddField("Parent channel: ", $"https://discord.com/channels/{guildId}/{channel.Id}", inline: true);
            await loggingChannel.SendMessageAsync(embed: embedBuilder.Build());
        });


    }

    #endregion

    #region User logs
    public async Task UserLeft(SocketGuild guild, SocketUser user)
    {
        ulong guildId = guild.Id;

        if (!GuildService.GuildIsInitialized(guildId)) return;
        AuditingSettings settings = await GetGuildAuditingSettings(guildId);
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
        ulong guildId = guild.Id;

        if (!GuildService.GuildIsInitialized(guildId)) return;
        AuditingSettings settings = await GetGuildAuditingSettings(guildId);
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
