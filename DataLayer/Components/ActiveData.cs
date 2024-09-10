using DataLayer.Components.Json;
using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.GlobalData.GlobalEmotes;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules;
using Discord;
using Discord.Rest;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DataLayer.Components;

public static class ActiveData
{
    private const int JsonFileEndingLength = 5;

    public static GlobalData GlobalData { get; private set; } = new();

    private static ConcurrentDictionary<ulong, ServerData> ServerDatas { get; } = [];

    private static SemaphoreSlim GlobalDataSemaphore { get; } = new SemaphoreSlim(1, 1);

    private static ConcurrentDictionary<ulong, SemaphoreSlim> ServerDataSemaphores { get; } = [];

    #region LoadedServers
    public static IEnumerable<ulong> LoadedServerIDs => ServerDatas.Keys;

    public static bool TryAddServer(ulong serverID, ServerData data) => ServerDatas.TryAdd(serverID, data);

    public static ServerData GetServer(ulong serverID)
    {
        if (!ServerDatas.TryGetValue(serverID, out ServerData data)) throw new KeyNotFoundException("There was no server found to operate this action on. Try using /init_server");
        return data;
    }
    #endregion

    #region GlobalData
    public static Emote RandomEmote(EmoteType type) => GlobalData.RandomEmote(type);

    public static ReadOnlyCollection<ReactionEmote> GetEmotes(EmoteType type) => GlobalData.ReactionEmoteData.EmoteReactions[type].AsReadOnly();

    public static DiscordUser AddOrUpdateUser(ulong userID, Func<ulong, DiscordUser, DiscordUser> updateValueFactory) => GlobalData.UserDatas.AddOrUpdateUser(userID, updateValueFactory);

    public static void AddServicePresenceToUser(ulong userID, ulong guildID, ServicePresence presence)
    {
        ServicePresence ServicePresenceUpdateValueFactory(ulong guildID, ServicePresence oldPresence) => oldPresence | presence;

        DiscordUser UpdateValueFactory(ulong userID, DiscordUser user)
        {
            user.ServicePresencePerServer.AddOrUpdate(guildID, ServicePresence.ReactionModule, ServicePresenceUpdateValueFactory);
            return user;
        }

        AddOrUpdateUser(userID, UpdateValueFactory);
    }
    #endregion

    #region Loading/Saving
    public async static Task LoadAll()
    {
        await LoadGlobalData();
        await LoadServerDatas();
    }

    public async static Task SaveAll()
    {
        await SaveGlobalData();
        await SaveServerDatas();
    }

    public async static Task LoadGlobalData()
    {
        await GlobalDataSemaphore.WaitAsync();
        try
        {
            await using FileStream stream = File.OpenRead($@"{Folders.DataPath}\GlobalData.json");

            if ((GlobalData = (await JsonSerializer.DeserializeAsync<GlobalData>(stream, JsonOptions.Options))!) == null)
            {
                await Logger.Log("To prevent saving broken data, the server shut down.", LogSeverity.Critical);
                Environment.FailFast("To prevent saving broken data, the server shut down.");
                return;
            }

            await Logger.Log($"Loaded GlobalData successfully", source: "DataLoad");
        }
        finally
        {
            GlobalDataSemaphore.Release();
        }
    }

    public async static Task SaveGlobalData()
    {
        await GlobalDataSemaphore.WaitAsync();
        try
        {
            await using FileStream stream = File.Create($@"{Folders.DataPath}\GlobalData.json");
            await JsonSerializer.SerializeAsync(stream, GlobalData, JsonOptions.Options);
            await Logger.Log($"Saved GlobalData successfully", source: "DataLoad");
        }
        finally
        {
            GlobalDataSemaphore.Release();
        }
    }

    public async static Task LoadServerDatas()
    {
        foreach (string path in Directory.EnumerateFiles($@"{Folders.DataPath}\ServerDatas"))
        {
            int start = path.LastIndexOf('\\') + 1;
            ulong serverID = ulong.Parse(path.AsSpan(start, path.Length - start - JsonFileEndingLength));

            ServerDataSemaphores[serverID] = new(1, 1);
            await ServerDataSemaphores[serverID].WaitAsync();
            try
            {
                await using FileStream stream = File.OpenRead(path);
                ServerDatas[serverID] = await JsonSerializer.DeserializeAsync<ServerData>(stream, JsonOptions.Options);

                await Logger.Log($"Loaded ServerData for Guild with ID {serverID}", source: "DataLoad");
            }
            finally
            {
                ServerDataSemaphores[serverID].Release();
            }
        }
    }

    public async static Task SaveServerDatas()
    {
        foreach(ulong id in ServerDatas.Keys)
        {
            await SaveServerData(id);
        }
    }

    public async static Task SaveServerData(ulong serverID) => await SaveServerData(ServerDatas[serverID]);

    public async static Task SaveServerData(ServerData data)
    {
        ulong serverID = data.ServerID;

        await ServerDataSemaphores[serverID].WaitAsync();
        try
        {
            await using FileStream stream = File.Create($@"{Folders.DataPath}\ServerDatas\{serverID}.json");
            await JsonSerializer.SerializeAsync(stream, data, JsonOptions.Options);
        }
        finally
        {
            ServerDataSemaphores[serverID].Release();
        }

        await Logger.Log($"Saved server data for server with ID: {serverID}", source: "DataSave");
    }
    #endregion
}
