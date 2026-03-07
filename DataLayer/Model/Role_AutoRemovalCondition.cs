using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey(nameof(TargetRoleId))]
public class Role_AutoRemovalCondition(ulong targetRoleId)
{
    public AutoRemoveType AutoRemoveType { get; set; } = AutoRemoveType.None;
    public bool Enabled { get; set; } = false;
    public ulong TargetRoleId { get; init; } = targetRoleId;
    public required DiscordGuild Guild { get; init; }
}
