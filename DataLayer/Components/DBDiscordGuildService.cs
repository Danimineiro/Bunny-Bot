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

    public async Task<bool> TryInitializeGuild(ulong guildId)
    {
        if (DbContext.DiscordGuilds.Find(guildId) is not null) return false;

        DbContext.Add(new DiscordGuild(guildId));
        await DbContext.SaveChangesAsync();
        return true;
    }
}
