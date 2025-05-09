using DataLayer.Model.GlobalData.GlobalUsers;

namespace DataLayer.Model.GlobalData;
public interface IGlobalUserService
{
    public Task AddUploadedEmojiId(ulong userId, ulong emoteId);
    public Task RemoveUploadedEmojiIDFromUser(ulong userId, ulong emoteId);

    public Task AddServicePresence(ulong userId, ulong guildId, ServicePresence presence);
    public Task RemoveServicePresence(ulong userId, ulong guildId, ServicePresence presence);
    public Task UpdateUserLastSeen(ulong userId);
    public Task<DiscordUser> GetOrCreateUser(ulong userId);

    public OldDiscordUser[] DiscordUsers { get; }
}
