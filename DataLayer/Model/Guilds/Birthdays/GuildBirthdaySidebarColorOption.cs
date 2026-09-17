using DataLayer.Model.Guilds;
using Discord;

namespace DataLayer.Model.Guilds.Birthdays;
public record GuildBirthdaySidebarColorOption(Color Color)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();

    public Color Color { get; init; } = Color;

    public required DiscordGuild Guild { get; init; }
}
