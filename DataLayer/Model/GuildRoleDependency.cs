using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace DataLayer.Model;

[PrimaryKey(nameof(RoleId), nameof(DependentRoleId), "GuildId")]
public record GuildRoleDependency(ulong RoleId, ulong DependentRoleId)
{
    public ulong RoleId { get; private init; } = RoleId;
    public ulong DependentRoleId { get; private init; } = DependentRoleId;
    public required DiscordGuild Guild { get; init; }
}
