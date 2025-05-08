using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey(nameof(ChannelId), nameof(MessageId), "GuildId")]
public record GuildReactionRoleMessage(ulong ChannelId, ulong MessageId)
{
    public ulong ChannelId { get; private init; } = ChannelId;
    public ulong MessageId { get; private init; } = MessageId;

    public required DiscordGuild Guild { get; init; }
}
