using DataLayer.Model.Guilds;

namespace DataLayer.Model.Guilds.UserLogs;

public record GuildUserInformation
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public required DiscordGuild Guild { get; init; }
    public required DiscordUser User { get; init; }
}
