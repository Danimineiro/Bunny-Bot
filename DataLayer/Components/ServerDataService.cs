using DataLayer.Components.Json;
using DataLayer.Model;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace DataLayer.Components;

public class ServerDataService(IDiscordClientLogger logger) : IServerDataService, IServiceInitializable
{
    private const int JsonFileEndingLength = 5;

    private ConcurrentDictionary<ulong, ServerData> ServerDatas { get; } = [];
    private SemaphoreSlim GlobalDataSemaphore { get; } = new SemaphoreSlim(1, 1);
    private ConcurrentDictionary<ulong, SemaphoreSlim> ServerDataSemaphores { get; } = [];

    private IDiscordClientLogger Logger { get; } = logger;

    #region LoadedServers
    public IEnumerable<ulong> LoadedServerIDs => ServerDatas.Keys;

    public bool TryAddServer(ulong serverID, ServerData data)
    {
        ServerDataSemaphores[serverID] = new(1, 1);
        return ServerDatas.TryAdd(serverID, data);
    }

    public void AddOrCreateBirthdayEntryInGuild(int month, int day, ulong guildID, params ulong[] userIDs)
    {
        GetGuildData(guildID).BirthdayModule.AddOrCreateBirthdayEntry(month, day, userIDs);
    }

    public void RemoveBirthdayEntryInGuild(ulong guildID, params ulong[] userIDs)
    {
        GetGuildData(guildID).BirthdayModule.RemoveExistingUserBirthdays(userIDs);
    }

    public bool HasDataForGuild(ulong guildId) => ServerDatas.ContainsKey(guildId);

    public bool TryGetGuildData(ulong guildID, [NotNullWhen(true)] out ServerData? data) => ServerDatas.TryGetValue(guildID, out data);

    public ServerData GetGuildData(ulong guildID)
    {
        if (!ServerDatas.TryGetValue(guildID, out ServerData? data)) throw new KeyNotFoundException("There was no server found to operate this action on. Try using /init_server");
        return data;
    }

    public void AppendLogMessageForGuild(ulong guildID, ReadOnlySpan<char> message) => GetGuildData(guildID).SettingsModule.AppendLogMessage(message);

    public DateTimeOffset GetTimeOffset(ServerData guildData) => guildData.ServerDateTimeOffset;
    #endregion

    #region Loading/Saving
    public async Task LoadAll() => await LoadServerDatas();

    public async Task SaveAll() => await SaveServerDatas();

    public async Task LoadServerDatas()
    {
        Directory.CreateDirectory($@"{Folders.DataPath}/ServerDatas/");
        foreach (string path in Directory.EnumerateFiles($@"{Folders.DataPath}/ServerDatas"))
        {
            int start = Environment.OSVersion.Platform == PlatformID.Win32NT ? path.LastIndexOf('\\') + 1 : path.LastIndexOf('/') + 1;
            ulong serverID = ulong.Parse(path.AsSpan(start, path.Length - start - JsonFileEndingLength));

            ServerDataSemaphores[serverID] = new(1, 1);
            await ServerDataSemaphores[serverID].WaitAsync();
            try
            {
                await using FileStream stream = File.OpenRead(path);
                ServerDatas[serverID] = (await JsonSerializer.DeserializeAsync<ServerData>(stream, JsonOptions.Options))!;

                await Logger.Log($"Loaded ServerData for Guild with ID {serverID}", source: "DataLoad");
            }
            finally
            {
                ServerDataSemaphores[serverID].Release();
            }
        }
    }

    public async Task SaveServerDatas()
    {
        foreach (ulong id in ServerDatas.Keys)
        {
            await SaveServerData(id);
        }
    }

    public async Task SaveServerData(ulong serverID) => await SaveServerData(ServerDatas[serverID]);

    public async Task SaveServerData(ServerData data)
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

        await Logger.Log($"Saved server data for server with ID: {serverID}", source: "DataSave");
    }

    public async Task BackupAllData()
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

    void IServiceInitializable.InitService() => LoadAll().Wait();
}
