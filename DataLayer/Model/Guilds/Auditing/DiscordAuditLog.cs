using Discord;

namespace DataLayer.Model.Guilds.Auditing;

public class DiscordAuditLog(ulong Id, DateTimeOffset CreatedAt, ActionType Action)
{
    public ulong Id { get; private init; } = Id;

    public DateTimeOffset CreatedAt { get; private init; } = CreatedAt;

    public ActionType Action { get; private init; } = Action;

    public required DiscordUser User { get; init; }
    public required DiscordGuild Guild { get; init; }
}
