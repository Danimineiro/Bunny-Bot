using DataLayer.Model;
using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Model.Guilds.UserLogs;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Utils;

public static class DiscordDbContextHelper
{
    extension(DiscordDbContext context)
    {
        public async Task<AutoRemovalSettings> GetOrCreateAutoRemovalSettings(ulong guildId)
        {
            if (await context.AutoRemovalSettings.SingleOrDefaultAsync(settings => settings.Guild.Id == guildId) is AutoRemovalSettings settings) return settings;

            DiscordGuild discordGuild = await context.DiscordGuilds.FirstAsync(guild => guild.Id == guildId);
            settings = new() { Guild = discordGuild };
            context.Add(settings);
            await context.SaveChangesAsync();

            return settings;
        }

        public async Task<DiscordUser> GetOrCreateUser(ulong userId)
        {
            if (await context.DiscordUsers.SingleOrDefaultAsync(user => user.Id == userId) is DiscordUser user) return user;

            user = new(userId);
            context.DiscordUsers.Add(user);
            await context.SaveChangesAsync();

            return user;
        }

        //public async Task<GuildUserInformation> GetOrCreateGuildUserInformation(DiscordUser user, DiscordGuild guild, GuildChannel? guildChannel = null)
        //{

        //}
    }
}
