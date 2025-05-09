using DataLayer.Components.Json;
using DataLayer.Components;
using System.Collections.Concurrent;
using System.Text.Json;
using DataLayer.Model.ServiceModules;

namespace DataLayer.Model.GlobalData.GlobalUsers;

public sealed class UserService : IGlobalUserService, ISaveableModule, IServiceInitializable
{
    private IDiscordClientLogger Logger { get; }
    private static SemaphoreSlim FileSemaphore { get; } = new(1, 1);
    private static string UserDataPath { get; } = Path.Combine(Folders.DataPath, nameof(UserService) + ".json");

    private ConcurrentDictionary<ulong, OldDiscordUser> DiscordUsers { get; init; } = [];

    public UserService(IDiscordClientLogger logger)
    {
        Logger = logger;
        
        if (!File.Exists(UserDataPath)) return;

        using FileStream stream = File.OpenRead(UserDataPath);
        DiscordUsers = JsonSerializer.Deserialize<ConcurrentDictionary<ulong, OldDiscordUser>>(stream, JsonOptions.Options) ?? [];
        Logger.LogInformation("Loaded Userdata successfully.", nameof(UserService)).Wait();
    }

    OldDiscordUser[] IGlobalUserService.DiscordUsers => [.. DiscordUsers.Values];

    public Task AddUploadedEmojiId(ulong userID, ulong emoteID)
    {
        if (DiscordUsers.TryGetValue(userID, out OldDiscordUser user)) 
        {
            if (!user.UploadedEmoji.Add(emoteID)) return Task.CompletedTask;

            UpdateUserLastSeen(userID);
            return Task.CompletedTask;
        }
        ;

        DiscordUsers[userID] = new()
        {
            UserID = userID,
            UploadedEmoji = [emoteID]
        };
        return Task.CompletedTask;
    }

    public Task RemoveUploadedEmojiIDFromUser(ulong userID, ulong emoteID)
    {
        if (!DiscordUsers.TryGetValue(userID, out OldDiscordUser user)) return Task.CompletedTask;

        if (!user.UploadedEmoji.Remove(emoteID)) return Task.CompletedTask;

        return Task.CompletedTask;
    }

    public Task RemoveServicePresence(ulong userID, ulong guildID, ServicePresence presence)
    {
        if (presence == ServicePresence.None) throw new ArgumentException($"Can't remove {nameof(ServicePresence)} of {presence}.");

        if (!DiscordUsers.TryGetValue(userID, out OldDiscordUser user)) return Task.CompletedTask;
        user.ServicePresencePerServer[guildID] &= ~presence;

        return Task.CompletedTask;
    }

    public Task AddServicePresence(ulong userID, ulong guildID, ServicePresence presence)
    {
        AddOrUpdateUserPresence(userID, guildID, presence);

        return Task.CompletedTask;
    }

    public OldDiscordUser AddOrUpdateUserPresence(ulong userID, ulong guildID, ServicePresence presence)
    {
        if (presence == ServicePresence.None) throw new ArgumentException($"Can't add or update {nameof(ServicePresence)} of {presence}.");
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

    public Task UpdateUserLastSeen(ulong userID)
    {
        if (DiscordUsers.TryGetValue(userID, out OldDiscordUser user))
        {
            DiscordUsers[userID] = user with { LastSeen = DateTime.UtcNow };
        }

        return Task.CompletedTask;
    }

    public async Task SaveModule()
    {
        await FileSemaphore.WaitAsync();
        try
        {
            await using FileStream stream = File.Create(UserDataPath);
            await JsonSerializer.SerializeAsync(stream, DiscordUsers, JsonOptions.Options);
            await Logger.Log($"Saved GlobalData successfully", source: "DataLoad");
        }
        finally
        {
            FileSemaphore.Release();
        }
    }
}
