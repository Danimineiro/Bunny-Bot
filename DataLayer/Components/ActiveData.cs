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

    public static bool TryAddServer(ulong serverID, ServerData data)
    {
        ServerDataSemaphores[serverID] = new(1, 1);
        return ServerDatas.TryAdd(serverID, data);
    }

    public static async Task AddOrCreateBirthdayEntryInGuild(int month, int day, ulong guildID, params ulong[] userIDs)
    {
        GetServer(guildID).BirthdayModule.AddOrCreateBirthdayEntry(month, day, userIDs);
        await SaveServerData(guildID);
    }

    public static async Task RemoveBirthdayEntryInGuild( ulong guildID, params ulong[] userIDs)
    {
        GetServer(guildID).BirthdayModule.RemoveExistingUserBirthdays(userIDs);
        await SaveServerData(guildID);
    }

    public static ServerData GetServer(ulong serverID)
    {
        if (!ServerDatas.TryGetValue(serverID, out ServerData data)) throw new KeyNotFoundException("There was no server found to operate this action on. Try using /init_server");
        return data;
    }
    #endregion

    #region GlobalData
    public static Emote RandomEmote(EmoteType type) => GlobalData.RandomEmote(type);

    public static ReadOnlyCollection<ReactionEmote> GetEmotes(EmoteType type) => GlobalData.ReactionEmoteData.EmoteReactions[type].AsReadOnly();

    private static DiscordUser AddOrUpdateUser(ulong userID, ulong guildID, ServicePresence presence) => GlobalData.UserDatas.AddOrUpdateUser(userID, guildID, presence);
    public static async Task AddServicePresenceToUserAsync(ulong userID, ulong guildID, ServicePresence presence)
    {
        AddServicePresenceToUser(userID,guildID,presence);
        await SaveGlobalData();
    }
    public static void AddServicePresenceToUser(ulong userID, ulong guildID, ServicePresence presence)
    {
        if (presence == ServicePresence.None) throw new ArgumentException($"Can't add {nameof(ServicePresence)} of {presence} to user.");
        AddOrUpdateUser(userID, guildID, presence);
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
            string path = $@"{Folders.DataPath}/GlobalData.json";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Folders.DataPath);
                await Logger.Log($"Creating new GlobalData.json @ {path}", source:"DataLoad");
                await using FileStream newFileStream = File.Create(path);
                await JsonSerializer.SerializeAsync(newFileStream,new GlobalData(), JsonOptions.Options);
            }
            await using FileStream stream = File.OpenRead(path);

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
            await using FileStream stream = File.Create($@"{Folders.DataPath}/GlobalData.json");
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
        Directory.CreateDirectory($@"{Folders.DataPath}/ServerDatas/");
        foreach (string path in Directory.EnumerateFiles($@"{Folders.DataPath}/ServerDatas"))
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

    public async static Task BackupAllData()
    {
        Directory.CreateDirectory($@"{Folders.DataPath}/ServerDatas/Backups");
        Directory.CreateDirectory($@"{Folders.DataPath}/Backups/");

        await SaveAll();

        await GlobalDataSemaphore.WaitAsync();
        try
        {
            File.Copy($@"{Folders.DataPath}/GlobalData.json", $@"{Folders.DataPath}/Backups/GlobalData_{Ulid.NewUlid()}.json");
        }
        finally
        {
            GlobalDataSemaphore.Release();
        }

        foreach (ulong guildID in ServerDatas.Keys)
        {
            await ServerDataSemaphores[guildID].WaitAsync();
            try
            {
                File.Copy($@"{Folders.DataPath}/ServerDatas/{guildID}.json", $@"{Folders.DataPath}/ServerDatas/Backups/{guildID}_{Ulid.NewUlid()}.json");
            }
            finally
            {
                ServerDataSemaphores[guildID].Release();
            }
        }
    }
    #endregion
}
