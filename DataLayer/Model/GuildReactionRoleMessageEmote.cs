using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

public record GuildReactionRoleMessageEmote(string EmoteString, ulong RoleId)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();

    public string EmoteString { get; private init; } = EmoteString;
    public ulong RoleId { get; private init; } = RoleId;

    public required GuildReactionRoleMessage GuildReactionRoleMessage { get; init; }
}
