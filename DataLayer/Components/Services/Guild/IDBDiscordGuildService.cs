using DataLayer.Model.Guilds;

namespace DataLayer.Components.Services.Guild;

public interface IDBDiscordGuildService
{
    public Task<DiscordGuild> GetGuild(ulong guildId);
    public bool GuildIsInitialized(ulong guildId);
    public Task<bool> TryInitializeGuild(ulong guildId);
    public IEnumerable<ulong> LoadedGuildIds { get; }
}
