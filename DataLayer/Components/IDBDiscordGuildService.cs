using DataLayer.Model;

namespace DataLayer.Components;
public interface IDBDiscordGuildService
{
    public DiscordGuild GetGuild(ulong guildId);

    public Task<bool> TryInitializeGuild(ulong guildId);
}
