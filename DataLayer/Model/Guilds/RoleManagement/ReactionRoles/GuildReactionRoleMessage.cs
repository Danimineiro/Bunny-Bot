using DataLayer.Components.Services;
using DataLayer.Model.Guilds;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model.Guilds.RoleManagement.ReactionRoles;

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

    public async Task<IMessage?> GetMessageAsync(SocketGuild guild)
    {
        SocketGuildChannel channel = guild.GetChannel(ChannelId);
        IMessage? message = channel.GetChannelType() switch
        {
            ChannelType.Text or ChannelType.PublicThread => await ((ISocketMessageChannel)channel).GetMessageAsync(MessageId),
            null => null,
            ChannelType other => throw new InvalidOperationException($"Couldn't interpret the channel type from channel with Id: {ChannelId}. Channel type is {other}")
        };

        return message;
    }

    public async Task ClearReactions(SocketGuild guild, IDiscordClientLogger logger)
    {
        IMessage? message = await GetMessageAsync(guild);
        if (message is null)
        {
            await logger.LogWarning($"Attempted to remove all reactions from a missing Message with Id: {MessageId}, in Channel with Id: {ChannelId}, in Guild with Id: {guild.Id}.", "Reactions");
            return;
        }

        foreach (string emoji in GuildReactionRoleMessageEmotes.Select(emote => emote.EmoteString))
        {
            if (!Emote.TryParse(emoji, out Emote emote)) continue;
            await message.RemoveAllReactionsForEmoteAsync(emote);

            await logger.LogInformation($"Removed {emote} reaction from Message with an Id of {MessageId}, in Channel with Id: {ChannelId}", "Reactions");
        }
    }
}
