using DataLayer.Model.Guilds.Generic;
using DataLayer.Utils;

namespace DataLayer.Components.Services.Guild;
public class GuildSettingsService(DiscordDbContext dbContext, IDiscordClientLogger logger) : IGuildSettingsService
{
    private IDiscordClientLogger Logger { get; } = logger;
    private DiscordDbContext DbContext { get; } = dbContext;

    public async Task ChangeSettings(ulong guildId, Action<GuildSettings> changeContext)
    {
        if (await DbContext.GuildSettings.FindAsync(guildId) is not GuildSettings settings) throw new KeyNotFoundException($"Couldn't find settings for Guild with Id of {guildId}. Was the guild initialized?");

        changeContext(settings); 
        
        try
        {
            await DbContext.SaveChangesAsync();
            await Logger.LogInformation($"Saved {nameof(GuildSettings)} for guild with Id: {guildId}.", "GuildSettings");
        }
        catch
        {            
            DbContext.Entry(settings).Reset();

            await Logger.LogWarning($"Resetting {nameof(GuildSettings)} with for guild with Id: {guildId} because changes could not be saved.", "GuildSettings");
            throw;
        }

        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"Saved {nameof(GuildSettings)} for guild with Id: {guildId}.", "GuildSettings");
    }

    public IGuildSettings GetReadonlyGuildSettings(ulong guildId)
    {
        if (DbContext.GuildSettings.Find(guildId) is not GuildSettings settings) throw new KeyNotFoundException($"Couldn't find settings for Guild with Id of {guildId}. Was the guild initialized?");

        return settings;
    }

    public async Task<IGuildSettings> GetReadonlyGuildSettingsAsync(ulong guildId)
    {
        if (await DbContext.GuildSettings.FindAsync(guildId) is not GuildSettings settings) throw new KeyNotFoundException($"Couldn't find settings for Guild with Id of {guildId}. Was the guild initialized?");

        return settings;
    }
}
