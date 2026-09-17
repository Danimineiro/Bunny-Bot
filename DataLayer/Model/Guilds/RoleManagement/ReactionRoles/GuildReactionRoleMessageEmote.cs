using DataLayer.Components.Services;
using Discord;
using Discord.WebSocket;

namespace DataLayer.Model.Guilds.RoleManagement.ReactionRoles;

public record GuildReactionRoleMessageEmote(string EmoteString, ulong RoleId)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();

    public string EmoteString { get; private init; } = EmoteString;
    public ulong RoleId { get; private init; } = RoleId;

    public required GuildReactionRoleMessage GuildReactionRoleMessage { get; init; }

    public async Task<bool> CreateReaction(SocketGuild guild, IDiscordClientLogger logger)
    {
        IMessage? message = await GuildReactionRoleMessage.GetMessageAsync(guild) ?? 
            throw new NullReferenceException($"The message doesn't exist anymore and Reactions can't be created on it.");

        IEmote iEmote;

        if (Emote.TryParse(EmoteString, out Emote emote)) iEmote = emote;
        else if (Emoji.TryParse(EmoteString, out Emoji emoji)) iEmote = emoji;
        else return false;

        if (message.Reactions.ContainsKey(iEmote)) return true;

        await message.AddReactionAsync(iEmote);
        await logger.Log($"Added {iEmote} reaction onto Message with an Id of {GuildReactionRoleMessage.MessageId} in Channel with Id {GuildReactionRoleMessage.ChannelId} for Role with Id: {RoleId}.", source: "ReactRoles");
        return true;
    }

    public async Task<bool> RemoveReaction(SocketGuild guild, IDiscordClientLogger logger)
    {
        IMessage message = await GuildReactionRoleMessage.GetMessageAsync(guild) ?? 
            throw new NullReferenceException($"The message doesn't exist anymore and Reactions can't be removed from it.");

        IEmote iEmote;

        if (Emote.TryParse(EmoteString, out Emote emote)) iEmote = emote;
        else if (Emoji.TryParse(EmoteString, out Emoji emoji)) iEmote = emoji;
        else return false;

        await message.RemoveAllReactionsForEmoteAsync(iEmote);
        await logger.Log($"Removed {iEmote} reaction from Message with an Id of {GuildReactionRoleMessage.MessageId} in Channel with Id {GuildReactionRoleMessage.ChannelId} for Role with Id: {RoleId}.", source: "ReactRoles");
        return true;
    }
}
