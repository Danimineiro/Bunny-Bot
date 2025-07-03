using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey(nameof(RoleId), nameof(DependentRoleId), "GuildId")]
public record GuildRoleDependency(ulong RoleId, ulong DependentRoleId)
{
    /// <summary>
    ///     The Id of a dependant role. It depends on the role with the <see cref="DependentRoleId"/>.
    /// </summary>
    public ulong RoleId { get; private init; } = RoleId;

    /// <summary>
    ///     The Id of a role that the role with <see cref="RoleId"/> depends on.
    /// </summary>
    public ulong DependentRoleId { get; private init; } = DependentRoleId;

    /// <summary>
    ///     The guild in which this dependency exists.
    /// </summary>
    public required DiscordGuild Guild { get; init; }
}
