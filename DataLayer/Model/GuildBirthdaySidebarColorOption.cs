using Discord;

namespace DataLayer.Model;
public record GuildBirthdaySidebarColorOption(Color Color)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();

    public Color Color { get; init; } = Color;

    public required DiscordGuild Guild { get; init; }
}
