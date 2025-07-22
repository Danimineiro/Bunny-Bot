using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DataLayer.Components;
public class MessageLoggingService(DiscordDbContext dbContext,IGuildSettingsService guildSettingsService, IDiscordClientLogger logger, IDBDiscordGuildService guildService) : IMessageLoggingService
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
    #endregion

    #region Message logs

    const string oldMSG = "Message not in cache (too old!)";
    public async Task MessageDeleted(Cacheable<IMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        //We can't do anything if the channels dont exist..
        if(channelArguments.Value is not SocketGuildChannel channel)
        {
            return;
        }
        AuditingSettings settings = await GetGuildAuditingSettings(channel.Guild.Id);
        if (!settings.ShouldBeLogging || settings.LoggingChannelID == null) return;
        SocketGuildChannel socketGuildChannel = channel.Guild.GetChannel(settings.LoggingChannelID.Value);
        if (socketGuildChannel is not IMessageChannel loggingChannel)
        {
            await GuildSettingsService.AppendLogMessageForGuild(channel.Guild.Id,$"The defined logging channel for Guild {channel.Guild.Id} is not a IMessageChannel!");
            return;
        }
       

        IUser? originalAuthor= messageArguments.Value?.Author ?? null;

        KeyValuePair<bool, IUser?> auditSearch = await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.ThreadDelete, channel.Guild, originalAuthor);
        IUser? user = auditSearch.Value;
        string messageContent = messageArguments.Value?.Content ?? oldMSG;
        messageContent = messageContent.Replace("`", " ");
        string name = user?.GlobalName ?? "Unknown";
        string channelName =  $"#{channel.Name}";
        if (messageArguments.Value != null)
        {
            channelName = $"https://discord.com/channels/{channel.Guild.Id}/{channel.Id}";
        }
        EmbedBuilder embedBuilder = new()
        {
            Author = new EmbedAuthorBuilder()
            {
                Name =originalAuthor?.GlobalName??(user?.GlobalName!=null?($"Deleted by admin {name}"):"Unknown")??"Unknown",
                IconUrl = originalAuthor?.GetDisplayAvatarUrl() ?? user?.GetDisplayAvatarUrl()?? string.Empty
            },
            Color=Color.DarkRed,
            Title=$"{name} deleted a message in {channelName}",
            Timestamp=DateTime.Now
        };
        
        embedBuilder.AddField("Original author:",  $"{originalAuthor?.Mention??"Unknown user"}", inline:true);
        embedBuilder.AddField("Deleted by:", $"{user?.Mention??"Unknown user"}", inline:true);
        embedBuilder.AddField("Content", $"```{messageContent}```");
        if (messageArguments.Value != null && messageArguments.Value.Attachments.Count>0)
        {
            
            embedBuilder.AddField("Attachments:", messageArguments.Value.Attachments.Count,true);
            foreach(IAttachment attachment in messageArguments.Value.Attachments)
            {
                embedBuilder.AddField("Url",attachment.Url,true);
            }
        }
        await loggingChannel.SendMessageAsync(embed:embedBuilder.Build());
    }

    public async Task MessageEdited(Cacheable<IMessage, ulong> messageArguments, SocketMessage message, ISocketMessageChannel channel)
    {
        //get guild channel
        if (channel is not SocketGuildChannel guildChannel) return;
        AuditingSettings settings = await GetGuildAuditingSettings(guildChannel.Guild.Id);
        if (!settings.ShouldBeLogging || settings.LoggingChannelID==null) return;
        SocketGuildChannel socketGuildChannel = guildChannel.Guild.GetChannel(settings.LoggingChannelID.Value);

        //check we can actually send messages
        if (socketGuildChannel is not IMessageChannel loggingChannel)
        {
            await GuildSettingsService.AppendLogMessageForGuild(guildChannel.Guild.Id, $"The defined logging channel for Guild {guildChannel.Guild.Id} is not a IMessageChannel!");
            return;
        }
        // Creating threads and pinning messages counts as editing them
        // If the content is the same, do nothing
        if (messageArguments.Value?.Content == message.Content)
        {
            return;
        }
        string messageURL = message.GetJumpUrl();
        string channelURL = $"https://discord.com/channels/{guildChannel.Guild.Id}/{channel.Id}";
        string messageContent = messageArguments.Value?.Content ?? oldMSG;
        messageContent = messageContent.Replace("`", "");
        EmbedBuilder embedBuilder = new()
        {
            Author = new EmbedAuthorBuilder()
            {
                Name = message.Author.GlobalName,
                IconUrl = message.Author.GetDisplayAvatarUrl()
            },
            Color = Color.Gold,
            Title = $"{message.Author.GlobalName} edited a message in {channelURL}",
            Timestamp = DateTime.Now,
            
        };

        embedBuilder.WithDescription($"[Jump to message]({messageURL})");
        embedBuilder.AddField("Original",$"```{ messageContent}```");
        embedBuilder.AddField("New", $"```{message.Content.Replace("`", " ")}```");
        embedBuilder.AddField("Author:", $"{message.Author.Mention}");
        await loggingChannel.SendMessageAsync(embed:embedBuilder.Build());
    }
    #endregion

    #region Threads / Forums
    public async Task ThreadDeleted(Cacheable<SocketThreadChannel, ulong> deletedThreadCache)
    {
        //We cant log in this context;
        if (deletedThreadCache.Value == null) return;
        SocketGuildChannel channel = deletedThreadCache.Value.ParentChannel;
        AuditingSettings settings = await GetGuildAuditingSettings(channel.Guild.Id);
        if (!settings.ShouldBeLogging || settings.LoggingChannelID == null) return;
        SocketGuildChannel socketGuildChannel = channel.Guild.GetChannel(settings.LoggingChannelID.Value);
        if (socketGuildChannel is not IMessageChannel loggingChannel)
        {
            await GuildSettingsService.AppendLogMessageForGuild(channel.Guild.Id, $"The defined logging channel for Guild {channel.Guild.Id} is not a IMessageChannel!");
            return;
        }
        SocketThreadUser? originalAuthor = deletedThreadCache.Value.Owner;

        KeyValuePair<bool, IUser?> auditSearch = await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.ThreadDelete, channel.Guild,originalAuthor);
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
        embedBuilder.AddField("Parent channel: ", $"https://discord.com/channels/{channel.Guild.Id}/{channel.Id}",inline:true);
        await loggingChannel.SendMessageAsync(embed: embedBuilder.Build());

    }

    #endregion

    #region User logs
    public async Task UserLeft(SocketGuild guild, SocketUser user)
    {
        ulong gID = guild.Id;
        AuditingSettings settings = await GetGuildAuditingSettings(gID);
        if (!settings.ShouldBeLogging || settings.LoggingChannelID == null) return;
        SocketGuildChannel socketGuildChannel = guild.GetChannel(settings.LoggingChannelID.Value);
        if (socketGuildChannel is not IMessageChannel loggingChannel)
        {
            await GuildSettingsService.AppendLogMessageForGuild(gID, $"The defined logging channel for Guild {gID} is not a IMessageChannel!");
            return;
        }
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
    }

    public async Task UserBanned(SocketGuild guild, SocketUser user)
    {
        ulong gID = guild.Id;
        AuditingSettings settings = await GetGuildAuditingSettings(gID);
        if (!settings.ShouldBeLogging || settings.LoggingChannelID == null) return;
        SocketGuildChannel socketGuildChannel = guild.GetChannel(settings.LoggingChannelID.Value);
        if (socketGuildChannel is not IMessageChannel loggingChannel)
        {
            await GuildSettingsService.AppendLogMessageForGuild(gID, $"The defined logging channel for Guild {gID} is not a IMessageChannel!");
            return;
        }
        KeyValuePair<bool, IUser?> auditSearch = await TrySearchForRecentAuditLogActionOfTypeAndGetUser(ActionType.Ban,guild);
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
    }
    #endregion
}
