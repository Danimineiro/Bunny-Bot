using System;

namespace DataLayer.Model;

public class AutoRemovalSettings(ulong targetRoleId)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public required DiscordGuild Guild { get; init; }
    public AutoRemoveType AutoRemoveType {get; set;} = AutoRemoveType.None;
    public ulong TargetRoleId { get; init; } = targetRoleId;
}
