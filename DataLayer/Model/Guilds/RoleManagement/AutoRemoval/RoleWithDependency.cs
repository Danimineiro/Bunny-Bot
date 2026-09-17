namespace DataLayer.Model.Guilds.RoleManagement.AutoRemoval;

public class RoleWithDependency(ulong RoleId)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public ulong RoleId { get; init; } = RoleId;

    public required DiscordGuild Guild { get; init; }
    public required RoleDependency RoleDependency { get; init; }
}
