namespace DataLayer.Model;

public class Role_AutoRemovalCondition(ulong targetRoleId)
{
    public AutoRemoveType AutoRemoveType { get; set; } = AutoRemoveType.None;
    public bool Enabled { get; set; }
    public ulong TargetRoleId { get; init; } = targetRoleId;
    public required DiscordGuild Guild { get; init; }
}
