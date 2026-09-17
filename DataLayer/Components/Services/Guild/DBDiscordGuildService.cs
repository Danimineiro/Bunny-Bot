using DataLayer.Model.Guilds;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Components.Services.Guild;

public class DBDiscordGuildService(DiscordDbContext dbContext) : IDBDiscordGuildService
{
    private DiscordDbContext DbContext { get; } = dbContext;

    public async Task<DiscordGuild> GetGuild(ulong guildId)
    {
        if (await DbContext.DiscordGuilds
            .Include(guild => guild.GuildBirthdaySettings)
            .Include(guild => guild.GuildSettings)
            .SingleOrDefaultAsync(guild => guild.Id == guildId) is DiscordGuild guild) return guild;

        throw new KeyNotFoundException($"Could not find Discord Guild with Id of {guildId}. Has the guild been initialized?");
    }

    public bool GuildIsInitialized(ulong guildId) => DbContext.DiscordGuilds.Any(guild => guild.Id == guildId);

    public async Task<bool> TryInitializeGuild(ulong guildId)
    {
        if (DbContext.DiscordGuilds.Find(guildId) is not null) return false;

        DbContext.Add(new DiscordGuild(guildId));
        await DbContext.SaveChangesAsync();
        return true;
    }

    public IEnumerable<ulong> LoadedGuildIds => [.. DbContext.DiscordGuilds.Select(guild => guild.Id).AsEnumerable()];
}
