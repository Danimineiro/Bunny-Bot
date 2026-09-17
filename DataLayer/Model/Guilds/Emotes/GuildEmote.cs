using DataLayer.Model.Guilds;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model.Guilds.Emotes;

[PrimaryKey(nameof(EmoteId))]
public record GuildEmote(ulong EmoteId, EmoteType EmoteType, string EmoteString)
{
    public ulong EmoteId { get; private set; } = EmoteId;
    public EmoteType EmoteType { get; set; } = EmoteType;
    public string EmoteString { get; set; } = EmoteString;
    public required DiscordGuild Guild { get; init; }
    public required DiscordUser Uploader { get; init; }

    public bool IsEmoteType(EmoteType type) => EmoteType.HasFlag(type);
}
