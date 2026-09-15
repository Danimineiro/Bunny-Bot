using DataLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace DataLayer;

public static class DiscordDbContextHelper
{
    extension(DiscordDbContext context)
    {
        public async Task<AutoRemovalSettings> GetOrCreateAutoRemovalSettings(ulong guildId)
        {
            if (await context.AutoRemovalSettings.FirstOrDefaultAsync(settings => settings.Guild.Id == guildId) is not AutoRemovalSettings settings)
            {
                DiscordGuild discordGuild = await context.DiscordGuilds.FirstAsync(guild => guild.Id == guildId);
                settings = new AutoRemovalSettings() { Guild = discordGuild };
                context.Add(settings);
                await context.SaveChangesAsync();
            }

            return settings;
        }
    }
}
