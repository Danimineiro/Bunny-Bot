using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DataLayer.Components;
public class MessageLoggingService(DiscordDbContext dbContext,IGuildSettingsService guildSettingsService, IDiscordClientLogger logger, IDBDiscordGuildService guildService, IGlobalUserService userService) : IMessageLoggingService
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

    public async Task ChangeAuditingSettings(ulong guildId, Action<AuditingSettings> changeContext)
    {
        
        changeContext(await GetGuildAuditingSettings(guildId));
       
        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"Saved audit settings for guild with Id: {guildId}.", "MessageLoggingSettings");
    }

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
        IReadOnlyCollection<RestAuditLogEntry> auditLogEntries = await channel.Guild.GetAuditLogsAsync(1,actionType:ActionType.MessageDeleted).FirstAsync();
        RestAuditLogEntry entry = auditLogEntries.First();

        IUser? originalAuthor= messageArguments.Value?.Author ?? null;
        
        IUser? user =originalAuthor;
        //Check if the message was deleted by an admin... if so, show them as responsible for deletion
        if(DateTime.UtcNow - entry.CreatedAt <= TimeSpan.FromMinutes(2))
        {
           user= entry.User;
        }
        string messageContent = messageArguments.Value?.Content ?? oldMSG;
        messageContent = messageContent.Replace("```", " ");
        string name = user?.GlobalName ?? "Unknown";
        EmbedBuilder embedBuilder = new()
        {
            Author = new EmbedAuthorBuilder()
            {
                Name =originalAuthor?.GlobalName??(user?.GlobalName!=null?($"Deleted by admin {name}"):"Unknown")??"Unknown",
                IconUrl = originalAuthor?.GetDisplayAvatarUrl() ?? user?.GetDisplayAvatarUrl()?? string.Empty
            },
            Color=Color.DarkRed,
            Title=$"{name} deleted a message in #{channel.Name}",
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
        string messageContent = messageArguments.Value?.Content ?? oldMSG;
        messageContent = messageContent.Replace("```", "");
        EmbedBuilder embedBuilder = new()
        {
            Author = new EmbedAuthorBuilder()
            {
                Name = message.Author.GlobalName,
                IconUrl = message.Author.GetDisplayAvatarUrl()
            },
            Color = Color.Gold,
            Title = $"{message.Author.GlobalName} edited a message in #{message.Channel.Name}",
            Timestamp = DateTime.Now,
            
        };

        embedBuilder.WithDescription($"[Jump to message]({message.GetJumpUrl()})");
        embedBuilder.AddField("Original",$"```{ messageContent}```");
        embedBuilder.AddField("New", $"```{message.Content.Replace("```", " ")}```");
        embedBuilder.AddField("Author:", $"{message.Author.Mention}");
        await loggingChannel.SendMessageAsync(embed:embedBuilder.Build());
    }
}
