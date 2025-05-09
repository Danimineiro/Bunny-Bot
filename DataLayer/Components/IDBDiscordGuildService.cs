using DataLayer.Model;

namespace DataLayer.Components;
public interface IDBDiscordGuildService
{
    public DiscordGuild GetGuild(ulong guildId);
}
