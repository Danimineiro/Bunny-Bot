using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DataLayer.Components;
public class MessageLoggingService(DiscordDbContext dbContext, IDiscordClientLogger logger, IDBDiscordGuildService guildService, IGlobalUserService userService) : IMessageLoggingService
{
    private async Task<AuditingSettings> GetGuildAuditingSettings(ulong guildId) => (await GuildService.GetGuild(guildId)).GuildAuditingSettings;
    private DiscordDbContext DbContext { get; } = dbContext;
    private IDBDiscordGuildService GuildService { get; } = guildService;
    private IGlobalUserService UserService { get; } = userService;
    private IDiscordClientLogger Logger { get; } = logger;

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
            await Logger.LogWarning($"The defined logging channel for Guild {channel.Guild.Id} is not a IMessageChannel!", "MessageLogging");
            return;
        }
        IReadOnlyCollection<RestAuditLogEntry> auditLogEntries = await channel.Guild.GetAuditLogsAsync(1,actionType:ActionType.MessageDeleted).FirstAsync();
        RestAuditLogEntry entry = auditLogEntries.First();

        IUser? originalAuthor= messageArguments.Value?.Author ?? null;
        IUser? user =originalAuthor;
        //Check if the message was deleted by an admin... if so, show them as responsible for deletion
        if(DateTime.UtcNow.AddMinutes(-1)<= entry.CreatedAt)
        {
           user= entry.User;
        }
        string messageContent = messageArguments.Value?.Content ?? oldMSG;
        messageContent = messageContent.Replace("`", "\\`");
        string name = user?.GlobalName ?? "Unknown";
        EmbedBuilder embedBuilder = new()
        {
            Author = new EmbedAuthorBuilder()
            {
                Name =name,
                IconUrl = user?.GetDisplayAvatarUrl() ?? string.Empty
            },
            Color=Color.DarkRed,
            Title=$"{name} deleted a message",
            Timestamp=DateTime.Now
        };
        embedBuilder.AddField("Original author:",  $"{originalAuthor?.Mention??"Unknown user"}");
        embedBuilder.AddField("Content", $"`{messageContent}`");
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
            await Logger.LogWarning($"The defined logging channel for Guild {guildChannel.Guild.Id} is not a IMessageChannel!", "MessageLogging");
            return;
        }
        string messageContent = messageArguments.Value?.Content ?? oldMSG;
        messageContent = messageContent.Replace("`", "\\`");
        EmbedBuilder embedBuilder = new()
        {
            Author = new EmbedAuthorBuilder()
            {
                Name = message.Author.Mention,
                IconUrl = message.Author.GetDisplayAvatarUrl()
            },
            Color = Color.Gold,
            Title = $"{message.Author.GlobalName} edited a message",
            Timestamp = DateTime.Now
        };
        embedBuilder.AddField("Original",$"`{ messageContent.Replace("`","\\`")}`");
        embedBuilder.AddField("New", $"`{message.Content}`");
        
        await loggingChannel.SendMessageAsync(embed:embedBuilder.Build());
    }
}
