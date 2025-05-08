using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey(nameof(EmoteId), nameof(RoleId), 
    $"{nameof(GuildReactionRoleMessage)}{nameof(GuildReactionRoleMessage.ChannelId)}",
    $"{nameof(GuildReactionRoleMessage)}{nameof(GuildReactionRoleMessage.MessageId)}",
    $"{nameof(GuildReactionRoleMessage)}{nameof(GuildReactionRoleMessage.Guild)}Id")]
public record GuildReactionRoleMessageEmote(ulong EmoteId, ulong RoleId)
{
    public ulong EmoteId { get; private init; } = EmoteId;
    public ulong RoleId { get; private init; } = RoleId;

    public required GuildReactionRoleMessage GuildReactionRoleMessage { get; init; }
}
