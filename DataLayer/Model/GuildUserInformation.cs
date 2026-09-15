namespace DataLayer.Model;

public record GuildUserInformation
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public required DiscordGuild Guild { get; init; }
    public required DiscordUser User { get; init; }
}
