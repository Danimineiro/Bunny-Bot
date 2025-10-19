using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey(nameof(ChannelId), nameof(MessageId), "GuildId")]
public record GuildReactionRoleMessage(ulong ChannelId, ulong MessageId)
{
    public ulong ChannelId { get; private init; } = ChannelId;
    public ulong MessageId { get; private init; } = MessageId;

    public required DiscordGuild Guild { get; init; }
    public List<GuildReactionRoleMessageEmote> GuildReactionRoleMessageEmotes { get; } = [];

    public void AddReactionEmote(string emoteString, ulong roleId)
    {
        GuildReactionRoleMessageEmotes.Add(new(emoteString, roleId) { GuildReactionRoleMessage = this });
    }

    public SocketTextChannel GetTextChannel(SocketGuild guild) => guild.GetTextChannel(ChannelId);

    public async Task<IMessage> GetMessageAsync(SocketGuild guild)
    {
        SocketGuildChannel channel = guild.GetChannel(ChannelId);
        IMessage message = channel.GetChannelType() switch
        {
            ChannelType.Text => await ((SocketTextChannel)channel).GetMessageAsync(MessageId),
            ChannelType.PublicThread => await ((SocketThreadChannel)channel).GetMessageAsync(MessageId),
            var type => throw new InvalidOperationException($"Couldn't interpret the channel type from channel with Id: {ChannelId}. Channel type is {type}")
        };

        return message;
    }

    public async Task ClearReactions(SocketGuild guild, IDiscordClientLogger logger)
    {
        IMessage message = await GetMessageAsync(guild);

        foreach (string emoji in GuildReactionRoleMessageEmotes.Select(emote => emote.EmoteString))
        {
            if (!Emote.TryParse(emoji, out Emote emote)) continue;
            await message.RemoveAllReactionsForEmoteAsync(emote);

            await logger.Log($"Removed {emote} reaction from Message with an Id of {MessageId} in Channel with Id {ChannelId}", source: "Reactions");
        }
    }
}
