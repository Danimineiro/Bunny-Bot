using System.Text.Json.Serialization;

namespace DataLayer.Model;

public readonly record struct ImageData()
{
    public required Ulid Ulid { get; init; } = Ulid.NewUlid(DateTimeOffset.UtcNow);

    public required string AuthorUrl { get; init; }

    public required string Author { get; init; }

    public required string ImageUrl { get; init; }

    public required string Title { get; init; }

    public required long UserID { get; init; }

    [JsonIgnore]
    public DiscordUser User { get; init; }
}
