using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules;

namespace DataLayer.Model.GlobalData;
public interface IGlobalUserService : ISaveableModule
{
    public UserOperationFailureReason AddUploadedEmojiId(ulong userID, ulong emoteID);
    public UserOperationFailureReason RemoveUploadedEmojiIDFromUser(ulong userID, ulong emoteID);

    public OldDiscordUser AddServicePresence(ulong userID, ulong guildID, ServicePresence presence) => AddOrUpdateUserPresence(userID, guildID, presence);
    public OldDiscordUser AddOrUpdateUserPresence(ulong userID, ulong guildID, ServicePresence presence);
    public void RemoveServicePresence(ulong userID, ulong guildID, ServicePresence presence);
    public void UpdateUserLastSeen(ulong userID);

    public OldDiscordUser[] DiscordUsers { get; }
}
