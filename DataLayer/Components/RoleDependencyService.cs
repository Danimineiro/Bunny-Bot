using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Components;
public class RoleDependencyService(DiscordDbContext dbContext) : IRoleDependencyService
{
    private DiscordDbContext DbContext { get; } = dbContext;

    public async Task AddRoleDependency(SocketGuild guild, SocketRole role, SocketRole dependentRole)
    {
        if (role.Id == dependentRole.Id) return;

        DiscordGuild discordGuild = await DbContext.DiscordGuilds.FirstAsync(entity => entity.Id == guild.Id);

        DbContext.Add(new GuildRoleDependency(role.Id, dependentRole.Id) { Guild = discordGuild });

        await DbContext.SaveChangesAsync();
    }

    public async Task<SocketRole[]> GetRolesToRemove(SocketGuildUser user)
    {
        ulong guildId = user.Guild.Id;
        HashSet<ulong> userRoles = [.. user.Roles.Select(role => role.Id)];

        HashSet<ulong> roleIdsToRemove = await DbContext.GuildRoleDependencies
            .Where(entity => entity.Guild.Id == guildId)
            .Where(entity => userRoles.Contains(entity.RoleId))
            .Where(entity => !userRoles.Contains(entity.DependentRoleId))
            .Select(entity => entity.RoleId)
            .ToHashSetAsync();

        SocketRole[] rolesToRemove = [.. user.Guild.Roles.Where(role => roleIdsToRemove.Contains(role.Id))];

        return rolesToRemove;
    }

    public Task RemoveRoleDependency(SocketGuild guild, SocketRole role, SocketRole dependentRole)
    {
        throw new NotImplementedException();
    }

    public async Task<SocketRole[]> GetDependantRoles(SocketRole role)
    {
        ulong roleId = role.Id;

        return await DbContext.GuildRoleDependencies
            .Where(dependency => dependency.DependentRoleId == roleId)
            .Select(dependency => dependency.RoleId)
            .AsAsyncEnumerable()
            .Select(dependantRoleId => role.Guild.GetRole(dependantRoleId))
            .ToArrayAsync();
    }

    public async Task ClearRoleDependencies(SocketRole role)
    {
        ulong roleId = role.Id;
        await DbContext.GuildRoleDependencies.Where(entry => entry.DependentRoleId == roleId).ExecuteDeleteAsync();
        
        DbContext.ChangeTracker.Clear();
    }
}
