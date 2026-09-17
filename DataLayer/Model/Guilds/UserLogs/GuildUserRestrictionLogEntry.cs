using DataLayer.Model.Guilds;

namespace DataLayer.Model.Guilds.UserLogs;

public class GuildUserRestrictionLogEntry
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();
    public required string CurrentDisplayName { get; init; }
    public AccessRestriction Restriction { get; init; }
    public required DateTimeOffset TimeStamp { get; init; }
    public required string Description { get; set; }
    public required DiscordGuild Guild { get; init; }
    public required DiscordUser User { get; init; }
}
