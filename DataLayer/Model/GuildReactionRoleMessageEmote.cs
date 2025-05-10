using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using System.Threading.Channels;

namespace DataLayer.Model;

public record GuildReactionRoleMessageEmote(string EmoteString, ulong RoleId)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();

    public string EmoteString { get; private init; } = EmoteString;
    public ulong RoleId { get; private init; } = RoleId;

    public required GuildReactionRoleMessage GuildReactionRoleMessage { get; init; }

    public async Task<bool> CreateReaction(SocketGuild guild, IDiscordClientLogger logger)
    {
        IMessage message = await GuildReactionRoleMessage.GetMessageAsync(guild);

        if (!Emote.TryParse(EmoteString, out Emote emote)) return false;

        if (message.Reactions.ContainsKey(emote)) return true;

        await message.AddReactionAsync(emote);
        await logger.Log($"Added {emote} reaction onto Message with an Id of {GuildReactionRoleMessage.MessageId} in Channel with Id {GuildReactionRoleMessage.ChannelId} for Role with Id: {RoleId}.", source: "ReactRoles");
        return true;
    }

    public async Task<bool> RemoveReaction(SocketGuild guild, IDiscordClientLogger logger)
    {
        IMessage message = await GuildReactionRoleMessage.GetMessageAsync(guild);

        if (!Emote.TryParse(EmoteString, out Emote emote)) return false;

        await message.RemoveAllReactionsForEmoteAsync(emote);
        await logger.Log($"Removed {emote} reaction from Message with an Id of {GuildReactionRoleMessage.MessageId} in Channel with Id {GuildReactionRoleMessage.ChannelId}for Role with Id: {RoleId}.", source: "ReactRoles");
        return true;
    }
}
