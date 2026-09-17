using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.Auditing;
using DataLayer.Utils;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;

namespace DataLayer.Components.Services.Guild;
public class MessageLoggingService(DiscordDbContext dbContext, IGuildSettingsService guildSettingsService, IDiscordClientLogger logger, IDBDiscordGuildService guildService, IDiscordAuditLogService auditLogService, DiscordSocketClient socketClient) : IMessageLoggingService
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
    private DiscordSocketClient SocketClient { get; } = socketClient;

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
    #endregion

    #region Message logs

    const string MESSAGE_NOT_CACHED = "The modified or deleted message was not cached and its contents could not be retrieved. (The message was probably too old.)";
    public async Task MessageDeleted(Cacheable<IMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        DateTimeOffset entryTime = DateTimeOffset.UtcNow;

        // We can't do anything if the channels dont exist..
        if (channelArguments.Value is not SocketGuildChannel channel) return;

        SocketGuild guild = channel.Guild;
        ulong guildId = guild.Id;

        if (!GuildService.GuildIsInitialized(guildId)) return;

        AuditingSettings settings = await GetGuildAuditingSettings(guildId);
        await settings.CanLog(guild, GuildSettingsService.OnLogChannelResolve, onCanLog: async loggingChannel =>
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

                if (!TryGetArgumentsForMessageDeleted(messageArguments.Value, auditLog, auditLogData, out IUser? author, out IUser? messageRemover))
                {
                    const string Message = "Tried to log a message deletion, but couldn't find an audit log entry because it was deleted by its author, and the message was likely not cached due to its age.";
                    await Logger.LogWarning(Message, "DeletionLogger");
                    await loggingChannel.SendMessageAsync(Message);

                    return;
                }

                if (SocketClient.CurrentUser.Id == author.Id) return;

                string messageContent = GetOriginalMessageContent(messageArguments);
                string channelMention = channel.Mention;

                string messageRemoverUserName = messageRemover.Username ?? "Unknown User";

                EmbedBuilder embedBuilder = CreateEmbedBuilderForDeletedMessage(messageRemover, channelMention, messageRemoverUserName);

                embedBuilder.AddField("Original author:", $"{CreateMentionValue(author)}", inline: true);
                embedBuilder.AddField("Deleted by:", $"{CreateMentionValue(messageRemover)}", inline: true);

                AddMessageMetaFieldsToEmbed(embedBuilder, messageArguments);
                AddMessageContentToEmbed(embedBuilder, "Content:", messageContent);
                AddAttachmentsToEmbed(embedBuilder, messageArguments);

                IEnumerable<EmbedBuilder> builders = embedBuilder
                    .SplitEmbedBuilderIfTooLong(() => CreateEmbedBuilderForDeletedMessage(messageRemover, channelMention, messageRemoverUserName))
                    .Concat(CreateOrGetExtraEmbeds(messageArguments));

                foreach (Embed[] embeds in builders.Select(builder => builder.Build()).Chunk(10)) // Discord Embed limit per message is 10
                {
                    await loggingChannel.SendMessageAsync(embeds: embeds);
                }

                await SendComponentsFromMessage(messageArguments.Value, loggingChannel);
                if (messageArguments.Value is SocketUserMessage socketUserMessage)
                {
                    foreach(IMessage message in socketUserMessage.ForwardedMessages.Select(snapshot => snapshot.Message))
                    {
                        await SendComponentsFromMessage(message, loggingChannel);
                    }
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

    private static async Task SendComponentsFromMessage(IMessage? message, IMessageChannel loggingChannel)
    {
        ComponentBuilderV2? componentBuilder = message?.Components.ToBuilder();
        MessageComponent? components = (componentBuilder?.ComponentCount() ?? 0) > 0 ? componentBuilder?.Build() : null;
        if (components is not null)
        {
            await loggingChannel.SendMessageAsync(components: components);
        }
    }

    private static void AddAttachmentsToEmbed(EmbedBuilder embedBuilder, Cacheable<IMessage, ulong> messageArguments)
    {
        if (!messageArguments.HasValue) return;

        IMessage message = messageArguments.Value;
        AddAttachmentsToEmbedCore(embedBuilder, message);
    }

    private static void AddAttachmentsToEmbedCore(EmbedBuilder embedBuilder, IMessage message)
    {
        if (message.Attachments.Count > 0)
        {
            embedBuilder.AddField("Number of Attachments:", message.Attachments.Count, true);

            // Max field count of 25, but you can only add up to 10 attachments, so this should be fine
            foreach (IAttachment attachment in message.Attachments)
            {
                embedBuilder.AddField("Url:", attachment.Url, true);
            }
        }
    }

    private static string CreateMentionValue(IUser user)
    {
        StringBuilder mentionBuilder = new(user.Mention ?? "Unknown User");
        if (user.IsBot) mentionBuilder.Append(" [APP]");
        return mentionBuilder.ToString();
    }

    private void AddMessageMetaFieldsToEmbed(EmbedBuilder embedBuilder, Cacheable<IMessage, ulong> messageArguments)
    {
        if (!messageArguments.HasValue) return;

        IMessage message = messageArguments.Value;
        AddMessageMetaFieldsToEmbedCore(embedBuilder, message);
    }

    private void AddMessageMetaFieldsToEmbedCore(EmbedBuilder embedBuilder, IMessage message)
    {
        if (message.Activity is not null) embedBuilder.AddField("Activity:", message.Activity);
        if (message.Application is not null) embedBuilder.AddField("Application:", message.Application);
        if (message.CallData is MessageCallData callData)
        {
            embedBuilder.AddField("Call participants:", string.Join(", ", callData.Participants.Select(userId => SocketClient.GetUser(userId).Mention)));
            embedBuilder.AddField("Call ended timestamp:", (callData.EndedTimestamp?.ToDiscordString(TimeFormat.ShortDateTime)) ?? "Call hasn't ended.");
        }

        if (message.Flags is not null) embedBuilder.AddField("Message flags:", message.Flags, true);
        if (message.Stickers.Count > 0) embedBuilder.AddField("Stickers:", string.Join(", ", message.Stickers.Select(sticker => sticker.Name)), true);
        if (message.Thread is not null) embedBuilder.AddField("Started thread:", message.Thread.Mention, true);
        if (message.EditedTimestamp is DateTimeOffset timeStamp) embedBuilder.AddField("Last edited at:", timeStamp.ToDiscordString(TimeFormat.ShortDateTime), true);
        if (message.Components.Count + message.Embeds.Count(embed => embed.Type is EmbedType.Rich) > 0) embedBuilder.AddField("Info:", "Components and embeds send will be attached below.");
    }

    private IEnumerable<EmbedBuilder> CreateOrGetExtraEmbeds(Cacheable<IMessage, ulong> messageArguments)
    {
        if (!messageArguments.HasValue) yield break;

        IMessage message = messageArguments.Value;
        foreach (EmbedBuilder? embedBuilder in message.Embeds
            .Where(embed => embed.Type is EmbedType.Rich)
            .Select(embed => embed.ToEmbedBuilder()))
        {
            yield return embedBuilder;
        }

        if (messageArguments.Value is SocketUserMessage socketUserMessage)
        {
            foreach (IMessage innerMessage in socketUserMessage.ForwardedMessages.Select(snapshot => snapshot.Message))
            {
                string innerAuthorMention = innerMessage.Author?.Mention ?? "Unknown User";
                EmbedBuilder builder = new()
                {
                    Author = new()
                    {
                        Name = innerAuthorMention,
                        IconUrl = innerMessage.Author?.GetDisplayAvatarUrl() ?? string.Empty
                    },
                    Color = Color.DarkPurple,
                    Title = $":x: deleted forwarded message by {innerAuthorMention}",
                    Timestamp = DateTime.Now
                };

                string messageContent = GetOriginalMessageContent(messageArguments);
                AddMessageMetaFieldsToEmbedCore(builder, innerMessage);
                AddMessageContentToEmbed(builder, "Content:", messageContent);
                AddAttachmentsToEmbedCore(builder, innerMessage);

                yield return builder;
            }
        }
    }

    private static EmbedBuilder CreateEmbedBuilderForDeletedMessage(IUser? messageRemover, string channelMention, string messageRemoverUserName)
    {
        return new()
        {
            Author = new()
            {
                Name = messageRemoverUserName,
                IconUrl = messageRemover?.GetDisplayAvatarUrl() ?? string.Empty
            },
            Color = Color.DarkRed,
            Title = $":x: {messageRemoverUserName} deleted a message in {channelMention}",
            Timestamp = DateTime.Now
        };
    }

    private bool TryGetArgumentsForMessageDeleted(IMessage? message, DiscordAuditLog? auditLog, MessageDeletedAuditLogProcessedData? auditLogData, [NotNullWhen(true)] out IUser? author, [NotNullWhen(true)] out IUser? messageRemover)
    {
        bool isAuditLogDataUnprocessed = auditLog != null && auditLogData != null && auditLogData.MessageCount > auditLogData.LoggingProcessedForMessageCount;

        if (message != null)
        {
            // Assume by default, that the message was removed by the user themselves
            messageRemover = author = message.Author;

            // If a matching audit log exists, use it to determine the deleting user
            if (isAuditLogDataUnprocessed && auditLogData!.Target.Id == message.Author.Id)
            {
                messageRemover = SocketClient.GetUser(auditLog!.User.Id);
            }

            return true;
        }

        // Figure out target and user even if the message wasn't cached, but an audit log entry is present
        if (isAuditLogDataUnprocessed)
        {
            messageRemover = SocketClient.GetUser(auditLog!.User.Id);
            author = SocketClient.GetUser(auditLogData!.Target.Id);
            return true;
        }

        // We can't figure out who wrote or deleted the message here because we didn't have it cached, nor was an audit log created
        messageRemover = null;
        author = null;
        return false;
    }

    private static string GetOriginalMessageContent(Cacheable<IMessage, ulong> messageArguments)
    {
        if (!messageArguments.HasValue) return MESSAGE_NOT_CACHED;

        IMessage message = messageArguments.Value;
        string messageContent = message.Content
            .Replace('`', ' '); // Remove code blocks and code formatting 

        if (string.IsNullOrWhiteSpace(messageContent))
        {
            messageContent = $"The deleted message had no content.";
        }

        return messageContent;
    }

    public async Task MessageEdited(Cacheable<IMessage, ulong> messageArguments, SocketMessage message, ISocketMessageChannel channel)
    {
        if (SocketClient.CurrentUser.Id == message.Author.Id) return;

        // We can't do anything if the channels dont exist..
        if (channel is not SocketGuildChannel guildChannel) return;
        SocketGuild guild = guildChannel.Guild;
        ulong guildId = guild.Id;

        if (!GuildService.GuildIsInitialized(guildId)) return;

        AuditingSettings settings = await GetGuildAuditingSettings(guildId);

        await settings.CanLog(guild, GuildSettingsService.OnLogChannelResolve, onCanLog: async loggingChannel =>
        {
            try
            {
                // Creating threads and pinning messages counts as editing them
                // If the content is the same, do nothing
                if (messageArguments.Value?.Content == message.Content) return;
                if (!HasValidEditedTimestamp(message, out DateTimeOffset? editedTimestamp)) return;

                string messageURL = message.GetJumpUrl();
                string channelMention = channel.Mention;
                string messageContent = messageArguments.Value?.Content ?? MESSAGE_NOT_CACHED;
                messageContent = messageContent.Replace("`", "");
                EmbedBuilder embedBuilder = CreateEmbedBuilderForEditedMessage(message, channelMention, editedTimestamp.Value);

                AddMessageContentToEmbed(embedBuilder, "Original:", messageContent);
                AddMessageContentToEmbed(embedBuilder, "New:", message.Content.Replace('`', ' '));

                AddMessageMetaFieldsToEmbed(embedBuilder, messageArguments);
                embedBuilder.AddField("Author:", $"{message.Author.Mention}");

                IEnumerable<EmbedBuilder> builders = embedBuilder
                    .SplitEmbedBuilderIfTooLong(() => CreateEmbedBuilderForEditedMessage(message, channelMention, editedTimestamp.Value))
                    .Concat(CreateOrGetExtraEmbeds(messageArguments));

                foreach (Embed[] embeds in builders.Select(builder => builder.Build()).Chunk(10))
                {
                    await loggingChannel.SendMessageAsync(embeds: embeds);
                }

                await SendComponentsFromMessage(messageArguments.Value, loggingChannel);
                if (messageArguments.Value is SocketUserMessage socketUserMessage)
                {
                    foreach (IMessage message in socketUserMessage.ForwardedMessages.Select(snapshot => snapshot.Message))
                    {
                        await SendComponentsFromMessage(message, loggingChannel);
                    }
                }
            }
            catch (Exception ex)
            {
                await loggingChannel.SendMessageAsync("Something went wrong when attempting to create a message regarding an edited message.\n" +
                    "Please contact the developers about this issue.");
                await Logger.LogError(ex, "Something went wrong when attempting to create a message regarding an edited message.", "DeletionLogger");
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
        await settings.CanLog(guild, GuildSettingsService.OnLogChannelResolve, onCanLog: async (IMessageChannel loggingChannel) =>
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
        await settings.CanLog(guild, GuildSettingsService.OnLogChannelResolve, onCanLog: async loggingChannel =>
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
        await settings.CanLog(guild, GuildSettingsService.OnLogChannelResolve, onCanLog: async loggingChannel =>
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

    public async Task UserKicked(SocketGuild guild, SocketUser user)
    {
        ulong guildId = guild.Id;

        if (!GuildService.GuildIsInitialized(guildId)) return;
        AuditingSettings settings = await GetGuildAuditingSettings(guildId);
        await settings.CanLog(guild, GuildSettingsService.OnLogChannelResolve, onCanLog: async loggingChannel =>
        {
            IUser? admin = (await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.Kick, guild))?.User;
            EmbedBuilder embedBuilder = new()
            {
                Author = new EmbedAuthorBuilder()
                {
                    Name = user.GlobalName,
                    IconUrl = user.GetDefaultAvatarUrl()
                },
                Color = Color.DarkRed,
                Title = $"{user.GlobalName} was kicked from {guild.Name}",
                Timestamp = DateTime.Now
            };
            embedBuilder.AddField("User:", user.Mention);
            embedBuilder.AddField("Kicked by:", admin?.Mention ?? "Unknown admin.");
            await loggingChannel.SendMessageAsync(embed: embedBuilder.Build());
        });
    }
    #endregion
}
