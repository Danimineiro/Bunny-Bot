using DataLayer.Model.Guilds;

namespace DataLayer.Model.Guilds.Images;
public record GuildImage(string AuthorUrl, string Author, string ImageUrl, string Title)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public string AuthorUrl { get; set; } = AuthorUrl;
    public string Author { get; set; } = Author;
    public string ImageUrl { get; set; } = ImageUrl;
    public string Title { get; set; } = Title;

    public required DiscordGuild Guild { get; init; }
    public required DiscordUser Uploader { get; init; }
}
