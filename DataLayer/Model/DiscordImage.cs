namespace DataLayer.Model;

public record DiscordImage
{
    public Ulid Id { get; init; } = Ulid.NewUlid(DateTimeOffset.UtcNow);

    public required string AuthorUrl { get; init; }

    public required string Author { get; init; }

    public required string ImageUrl { get; init; }

    public required string Title { get; init; }

    public required ulong UserID { get; init; }
}
