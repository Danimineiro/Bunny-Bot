namespace DataLayer.Model.Guilds.RoleManagement.AutoRemoval;

public class RoleDependency(ulong Snowflake, RoleDependencyType DependencyType)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public ulong Snowflake { get; init; } = Snowflake;

    public required DiscordGuild Guild { get; init; }
    public RoleDependencyType DependencyType { get; init; } = DependencyType;

    public List<RoleWithDependency> DependantRoles { get; } = [];
}

public enum RoleDependencyType
{
    Channel = 1
}
