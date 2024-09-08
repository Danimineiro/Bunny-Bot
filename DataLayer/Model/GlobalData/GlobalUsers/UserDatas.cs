using System.Collections.Concurrent;

namespace DataLayer.Model.GlobalData.GlobalUsers;

public record UserDatas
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

    public DiscordUser AddOrUpdateUser(ulong userID, Func<ulong, DiscordUser, DiscordUser> updateValueFactory)
    {
        return DiscordUsers.AddOrUpdate(userID, DiscordUser.Create, updateValueFactory);
    }

    public void UpdateUserLastSeen(ulong userID)
    {
        if (DiscordUsers.TryGetValue(userID, out DiscordUser user))
        {
            DiscordUsers[userID] = user with { LastSeen = DateTime.UtcNow };
        }
    }
}
