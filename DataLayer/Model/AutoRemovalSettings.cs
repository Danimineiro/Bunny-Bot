namespace DataLayer.Model;

public class AutoRemovalSettings
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public required DiscordGuild Guild { get; init; }
    public bool AutoRemovalEnabled { get; set; } = false;
}
