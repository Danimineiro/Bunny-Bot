using DataLayer.Model;

namespace DataLayer.Components;
public interface IDBDiscordGuildService
{
    public Task<DiscordGuild> GetGuild(ulong guildId);
    public bool GuildIsInitialized(ulong guildId);
    public Task<bool> TryInitializeGuild(ulong guildId);
    public IEnumerable<ulong> LoadedGuildIds { get; }
}
