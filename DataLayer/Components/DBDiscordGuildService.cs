using DataLayer.Model;

namespace DataLayer.Components;
public class DBDiscordGuildService(DiscordDbContext dbContext) : IDBDiscordGuildService
{
    private DiscordDbContext DbContext { get; } = dbContext;

    public DiscordGuild GetGuild(ulong guildId)
    {
        if (DbContext.DiscordGuilds.Find(guildId) is DiscordGuild guild) return guild;

        throw new KeyNotFoundException($"Could not find Discord Guild with Id of {guildId}. Has the guild been initialized?");
    }
}
