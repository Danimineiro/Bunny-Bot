using DataLayer.Components;
using DataLayer.Model.ServiceModules;
using System.Collections.Concurrent;

namespace DataLayer.Model.GlobalData.GlobalUsers;

public sealed class UserService : IGlobalUserService, ISaveableModule, IServiceInitializable
{
    private ConcurrentDictionary<ulong, OldDiscordUser> DiscordUsers { get; init; } = [];

    public UserService(IDiscordClientLogger logger) => throw new NotImplementedException();

    OldDiscordUser[] IGlobalUserService.DiscordUsers => throw new NotImplementedException();

    public Task AddUploadedEmojiId(ulong userID, ulong emoteID) => throw new NotImplementedException();

    public Task RemoveUploadedEmojiIDFromUser(ulong userID, ulong emoteID) => throw new NotImplementedException();

    public Task RemoveServicePresence(ulong userID, ulong guildID, ServicePresence presence) => throw new NotImplementedException();

    public Task AddServicePresence(ulong userID, ulong guildID, ServicePresence presence) => throw new NotImplementedException();

    public OldDiscordUser AddOrUpdateUserPresence(ulong userID, ulong guildID, ServicePresence presence) => throw new NotImplementedException();

    public Task UpdateUserLastSeen(ulong userID) => throw new NotImplementedException();

    public Task SaveModule() => throw new NotImplementedException();

    public Task<DiscordUser> GetOrCreateUser(ulong userId) => throw new NotImplementedException();
}
