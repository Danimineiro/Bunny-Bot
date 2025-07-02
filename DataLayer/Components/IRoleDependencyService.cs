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

    public Task<SocketRole[]> GetRolesToRemove(SocketGuildUser user);
}
