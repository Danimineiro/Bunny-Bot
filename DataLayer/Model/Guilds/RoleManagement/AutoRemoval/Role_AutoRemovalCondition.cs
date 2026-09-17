using DataLayer.Model.Guilds.UserLogs;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model.Guilds.RoleManagement.AutoRemoval;

[PrimaryKey(nameof(TargetRoleId))]
public class Role_AutoRemovalCondition(ulong targetRoleId)
{
    public AccessRestriction AutoRemoveType { get; set; } = AccessRestriction.Unrestricted;
    public bool Enabled { get; set; } = false;
    public ulong TargetRoleId { get; init; } = targetRoleId;
    public required DiscordGuild Guild { get; init; }
}
