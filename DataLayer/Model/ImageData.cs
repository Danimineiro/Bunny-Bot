namespace DataLayer.Model;

public readonly record struct ImageData()
{
    public required Ulid Ulid { get; init; } = Ulid.NewUlid(DateTimeOffset.UtcNow);

    public required string AuthorUrl { get; init; }

    public required string ImageUrl { get; init; }

    public required string Title { get; init; }

    public required DiscordUser User { get; init; }
}
