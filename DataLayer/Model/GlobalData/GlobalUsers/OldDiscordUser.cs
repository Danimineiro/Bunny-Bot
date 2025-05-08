using System.Collections.Concurrent;

namespace DataLayer.Model.GlobalData.GlobalUsers;

public readonly record struct OldDiscordUser()
{
    public required ulong UserID { get; init; }

    public ConcurrentDictionary<ulong, ServicePresence> ServicePresencePerServer { get; init; } = [];

    public HashSet<ulong> UploadedEmoji { get; init; } = [];

    public DateTime LastSeen { get; init; } = DateTime.UtcNow;

    public static OldDiscordUser Create(ulong ID) => ID;

    public static implicit operator OldDiscordUser(ulong ID) => new() { UserID = ID };

    public static implicit operator ulong(OldDiscordUser user) => user.UserID;
}
