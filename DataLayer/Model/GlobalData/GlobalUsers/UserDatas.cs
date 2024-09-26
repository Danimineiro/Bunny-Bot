using System.Collections.Concurrent;

namespace DataLayer.Model.GlobalData.GlobalUsers;

public sealed class UserDatas
{
    public ConcurrentDictionary<ulong, DiscordUser> DiscordUsers { get; init; } = [];

    public UserOperationFailureReason AddUploadedEmojiIDToUser(ulong userID, ulong emoteID)
    {
        if (DiscordUsers.TryGetValue(userID, out DiscordUser user)) 
        {
            if (!user.UploadedEmoji.Add(emoteID)) return UserOperationFailureReason.EmojiAlreadyPresent;
            
            UpdateUserLastSeen(userID);
            return default;
        };

        DiscordUsers[userID] = new()
        {
            UserID = userID,
            UploadedEmoji = [emoteID]
        };

        return default;
    }

    public UserOperationFailureReason RemoveUploadedEmojiIDFromUser(ulong userID, ulong emoteID)
    {
        if (!DiscordUsers.TryGetValue(userID, out DiscordUser user)) return UserOperationFailureReason.UserNotFound;
        
        if (!user.UploadedEmoji.Remove(emoteID)) return UserOperationFailureReason.EmojiNotFound;

        return default;
    }

    public void RemoveUserPresence(ulong userID, ulong guildID, ServicePresence presence)
    {
        if (!DiscordUsers.TryGetValue(userID, out DiscordUser user)) return;
        user.ServicePresencePerServer[guildID] &= ~presence;
    }

    public DiscordUser AddOrUpdateUserPresence(ulong userID, ulong guildID, ServicePresence presence)
    {
        return DiscordUsers.AddOrUpdate(userID, (userID) => new()
        {
            UserID = userID,
            ServicePresencePerServer = new([new(guildID, presence)]),
            LastSeen = DateTime.UtcNow
        }, (userID, oldUser) => 
        {
            oldUser.ServicePresencePerServer.AddOrUpdate(guildID, presence, (guildID, oldPresence) => oldPresence |= presence);
            return oldUser;
        });
    }

    public void UpdateUserLastSeen(ulong userID)
    {
        if (DiscordUsers.TryGetValue(userID, out DiscordUser user))
        {
            DiscordUsers[userID] = user with { LastSeen = DateTime.UtcNow };
        }
    }
}
