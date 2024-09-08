using System.Collections.Concurrent;

namespace DataLayer.Model.GlobalData.GlobalUsers;

public readonly record struct DiscordUser()
{
    public required ulong UserID { get; init; }

    public ConcurrentDictionary<ulong, ServicePresence> ServicePresencePerServer { get; init; } = [];

    public HashSet<ulong> UploadedEmoji { get; init; } = [];

    public DateTime LastSeen { get; init; } = DateTime.UtcNow;

    public static DiscordUser Create(ulong ID) => ID;

    public static implicit operator DiscordUser(ulong ID) => new() { UserID = ID };

    public static implicit operator ulong(DiscordUser user) => user.UserID;
}
