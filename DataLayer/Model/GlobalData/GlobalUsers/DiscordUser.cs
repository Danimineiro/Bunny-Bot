using DataLayer.Model.GlobalData.GlobalEmotes;

namespace DataLayer.Model.GlobalData.GlobalUsers;

public readonly record struct DiscordUser()
{
    public required ulong UserID { get; init; }

    public required Dictionary<ulong, ServicePresence> ServicePresencePerServer { get; init; } = [];

    public HashSet<ulong> UploadedEmoji { get; init; } = [];

    public required DateTime LastSeen { get; init; } = DateTime.UtcNow;
}
