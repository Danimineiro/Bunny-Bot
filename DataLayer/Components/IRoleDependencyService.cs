using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Components;
public interface IRoleDependencyService
{
    /// <summary>
    ///     Creates an entry in the database to mark a role as dependent on another role.
    /// </summary>
    /// <param name="guild">The guild for which the entry is created.</param>
    /// <param name="role">The dependant role.</param>
    /// <param name="dependentRole">The role, that the dependant role depends on.</param>
    public Task AddRoleDependency(SocketGuild guild, SocketRole role, SocketRole dependentRole);

    /// <summary>
    ///     Removes an entry in the database that marks a role as dependent on another role.
    /// </summary>
    /// <param name="guild">The guild for which the entry is created.</param>
    /// <param name="role">The dependant role.</param>
    /// <param name="dependentRole">The role, that the dependant role depends on.</param>
    public Task RemoveRoleDependency(SocketGuild guild, SocketRole role, SocketRole dependentRole);

    /// <summary>
    ///     Get all <see cref="SocketRole"/>s which depend on the provided <paramref name="role"/>.
    /// </summary>
    /// <param name="role">The <see cref="SocketRole"/> the returned <see cref="SocketRole"/>s depend on.</param>
    /// <returns>The dependant <see cref="SocketRole"/>s.</returns>
    public Task<SocketRole[]> GetDependantRoles(SocketRole role);

    /// <summary>
    ///     Looks at the roles the <paramref name="user"/> has and determines which roles they have, for which they do not fulfill every dependency.
    /// </summary>
    /// <param name="user">The <see cref="SocketGuildUser"/> to check.</param>
    /// <returns>The <see cref="SocketRole"/>s the <paramref name="user"/> has, but shouldn't have.</returns>
    public Task<SocketRole[]> GetRolesToRemove(SocketGuildUser user);

    /// <summary>
    ///     Removes all entries about roles depending on the given <paramref name="role"/>.
    /// </summary>
    /// <param name="role">The <see cref="SocketRole"/> to remove dependants from.</param>
    public Task ClearRoleDependencies(SocketRole role);
}
