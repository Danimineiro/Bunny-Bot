using DataLayer.Model.Guilds.Emotes;
using Discord;

namespace DataLayer.Components.Services.Guild;

public interface IReactionEmoteService
{
    public Task AddEmoteToGuild(ulong guildId, ulong uploaderId, ulong emoteId, EmoteType type, string emoteString);
    public Model.Guilds.Emotes.GuildEmote[] GetAllOfType(ulong guildId, EmoteType type);
    public bool IsEmotePresent(ulong guildId, ulong emoteId, EmoteType type);
    public Emote RandomEmote(ulong guildId, EmoteType type);
}
