using DataLayer.Model;
using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.AutoRemove;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Model.Guilds.UserLogs;
using Discord;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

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
            context.Add(user);
            await context.SaveChangesAsync();

            return user;
        }

        public async Task<GuildChannel?> TryGetGuildChannel(ulong guildId, ulong channelId)
        {
            DiscordGuild guild = await context.DiscordGuilds.SingleAsync(guild => guild.Id == guildId);

            return await context.GuildChannels.SingleOrDefaultAsync(channel => channel.Guild == guild && channel.Id == channelId);
        }

        public async Task<GuildChannel> CreateGuildChannel(ulong guildId, ulong channelId, ChannelType channelType)
        {
            DiscordGuild guild = await context.DiscordGuilds.SingleAsync(guild => guild.Id == guildId);

            if (await context.GuildChannels.SingleOrDefaultAsync(channel => channel.Guild == guild && channel.Id == channelId) is GuildChannel channel) return channel;

            channel = new(channelId) { Guild = guild, ChannelType = channelType };
            context.Add(channel);
            await context.SaveChangesAsync();

            return channel;
        }

        public async Task<GuildUserInformation> GetOrCreateGuildUserInformation(ulong userId, ulong guildId)
        {
            DiscordUser user = await context.GetOrCreateUser(userId);
            DiscordGuild guild = await context.DiscordGuilds.SingleAsync(guild => guild.Id == guildId);

            if (await context.GuildUserInformations.SingleOrDefaultAsync(info => info.User == user && info.Guild == guild) is GuildUserInformation userInfo) return userInfo;

            userInfo = new() 
            { 
                Guild = guild, 
                User = user 
            };

            context.Add(userInfo);
            await context.SaveChangesAsync();

            return userInfo;
        }
    }
}
