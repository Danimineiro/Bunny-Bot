using DataLayer.Model.Guilds.Generic;

namespace DataLayer.Model.Guilds.UserLogs;

public record GuildUserInformation
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public GuildChannel? UserLogChannel { get; set; }
    public required DiscordGuild Guild { get; init; }
    public required DiscordUser User { get; init; }
}
