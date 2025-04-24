using DataLayer.Components.Json;
using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace DataLayer.Components;

public static class ActiveData
{
    private const int JsonFileEndingLength = 5;

    public static LaunchVars LaunchVars { get; private set; } 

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

    public static void AddOrCreateBirthdayEntryInGuild(int month, int day, ulong guildID, params ulong[] userIDs)
    {
        GetGuildData(guildID).BirthdayModule.AddOrCreateBirthdayEntry(month, day, userIDs);
    }

    public static void RemoveBirthdayEntryInGuild(ulong guildID, params ulong[] userIDs)
    {
        GetGuildData(guildID).BirthdayModule.RemoveExistingUserBirthdays(userIDs);
    }

    public static bool HasDataForGuild(ulong guildId) => ServerDatas.ContainsKey(guildId);

    public static bool TryGetGuildData(ulong guildID, [NotNullWhen(true)] out ServerData? data) => ServerDatas.TryGetValue(guildID, out data);

    public static ServerData GetGuildData(ulong guildID)
    {
        if (!ServerDatas.TryGetValue(guildID, out ServerData? data)) throw new KeyNotFoundException("There was no server found to operate this action on. Try using /init_server");
        return data;
    }

    public static void AppendLogMessageForGuild(ulong guildID, ReadOnlySpan<char> message) => GetGuildData(guildID).SettingsModule.AppendLogMessage(message);

    public static DateTimeOffset GetTimeOffset(ServerData guildData) => guildData.ServerDateTimeOffset;
    #endregion

    #region GlobalData
    public static async Task AddServicePresenceToUserAsync(ulong userID, ulong guildID, ServicePresence presence)
    {
        AddServicePresenceToUser(userID, guildID, presence);
        await SaveGlobalData();
    }

    public static void AddServicePresenceToUser(ulong userID, ulong guildID, ServicePresence presence)
    {
        if (presence == ServicePresence.None) throw new ArgumentException($"Can't add {nameof(ServicePresence)} of {presence} to user.");
        GlobalData.UserDatas.AddOrUpdateUserPresence(userID, guildID, presence);
    }

    public static void RemoveServicePresenceFromUser(ulong userID, ulong guildID, ServicePresence presence)
    {
        if (presence == ServicePresence.None) throw new ArgumentException($"Can't remove {nameof(ServicePresence)} of {presence} from user.");
        GlobalData.UserDatas.RemoveUserPresence(userID, guildID, presence);
    }
    #endregion

    #region Loading/Saving
    public async static Task LoadAll()
    {
        await LoadLaunchVars();
        await LoadGlobalData();
        await LoadServerDatas();
    }

    public static async Task LoadLaunchVars()
    {
        Directory.CreateDirectory($@"{Folders.DataPath}/");
        await using FileStream stream = File.OpenRead($@"{Folders.DataPath}/launchSettings.json");
        LaunchVars = await JsonSerializer.DeserializeAsync<LaunchVars>(stream, JsonOptions.Options);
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
                await DiscordClientLogger.Log($"Creating new GlobalData.json @ {path}", source: "DataLoad");
                await using FileStream newFileStream = File.Create(path);
                await JsonSerializer.SerializeAsync(newFileStream, new GlobalData(), JsonOptions.Options);
            }
            await using FileStream stream = File.OpenRead(path);

            if ((GlobalData = (await JsonSerializer.DeserializeAsync<GlobalData>(stream, JsonOptions.Options))!) == null)
            {
                await DiscordClientLogger.Log("To prevent saving broken data, the server shut down.", LogSeverity.Critical);
                Environment.FailFast("To prevent saving broken data, the server shut down.");
                return;
            }

            await DiscordClientLogger.Log($"Loaded GlobalData successfully", source: "DataLoad");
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
            await DiscordClientLogger.Log($"Saved GlobalData successfully", source: "DataLoad");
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
            int start = Environment.OSVersion.Platform == PlatformID.Win32NT ? path.LastIndexOf('\\')+1:path.LastIndexOf('/') + 1;
            ulong serverID = ulong.Parse(path.AsSpan(start, path.Length - start - JsonFileEndingLength));

            ServerDataSemaphores[serverID] = new(1, 1);
            await ServerDataSemaphores[serverID].WaitAsync();
            try
            {
                await using FileStream stream = File.OpenRead(path);
                ServerDatas[serverID] = (await JsonSerializer.DeserializeAsync<ServerData>(stream, JsonOptions.Options))!;

                await DiscordClientLogger.Log($"Loaded ServerData for Guild with ID {serverID}", source: "DataLoad");
            }
            finally
            {
                ServerDataSemaphores[serverID].Release();
            }
        }
    }

    public async static Task SaveServerDatas()
    {
        foreach (ulong id in ServerDatas.Keys)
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
            await using FileStream stream = File.Create($@"{Folders.DataPath}/ServerDatas/{serverID}.json");
            await JsonSerializer.SerializeAsync(stream, data, JsonOptions.Options);
        }
        finally
        {
            ServerDataSemaphores[serverID].Release();
        }

        await DiscordClientLogger.Log($"Saved server data for server with ID: {serverID}", source: "DataSave");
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
