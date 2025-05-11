using DataLayer.Components.Json;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Threading.Tasks;

namespace DataLayer.Components;

public class GuildDataService(IDiscordClientLogger logger, IGuildSettingsService guildSettings) : IGuildDataService, IServiceInitializable
{
    private const int JsonFileEndingLength = 5;

    private ConcurrentDictionary<ulong, GuildData> ServerDatas { get; } = [];
    private SemaphoreSlim GlobalDataSemaphore { get; } = new SemaphoreSlim(1, 1);
    private ConcurrentDictionary<ulong, SemaphoreSlim> ServerDataSemaphores { get; } = [];

    private IDiscordClientLogger Logger { get; } = logger;
    private IGuildSettingsService SettingsService { get; } = guildSettings;

    #region LoadedServers
    public IEnumerable<ulong> LoadedGuildIds => ServerDatas.Keys;

    public bool TryAddServer(ulong serverID, GuildData data)
    {
        ServerDataSemaphores[serverID] = new(1, 1);
        return ServerDatas.TryAdd(serverID, data);
    }

    public void AddOrCreateBirthdayEntryInGuild(int month, int day, ulong guildId, params ulong[] userIDs)
    {
        GetGuildData(guildId).BirthdayModule.AddOrCreateBirthdayEntry(month, day, userIDs);
    }

    public void RemoveBirthdayEntryInGuild(ulong guildId, params ulong[] userIDs)
    {
        GetGuildData(guildId).BirthdayModule.RemoveExistingUserBirthdays(userIDs);
    }

    public bool HasDataForGuild(ulong guildId) => ServerDatas.ContainsKey(guildId);

    public bool TryGetGuildData(ulong guildId, [NotNullWhen(true)] out GuildData? data) => ServerDatas.TryGetValue(guildId, out data);

    public GuildData GetGuildData(ulong guildId)
    {
        if (!ServerDatas.TryGetValue(guildId, out GuildData? data)) throw new KeyNotFoundException("There was no server found to operate this action on. Try using /init_server");
        return data;
    }

    public async Task AppendLogMessageForGuild(ulong guildId, string message) => await SettingsService.ChangeSettings(guildId, settings => settings.AppendLogMessage(message));
    #endregion

    #region Loading/Saving
    public async Task LoadAll() => await LoadGuildDatas().ConfigureAwait(false);

    public async Task SaveAll() => await SaveServerDatas().ConfigureAwait(false);

    public async Task LoadGuildDatas()
    {
        Directory.CreateDirectory($@"{Folders.DataPath}/ServerDatas/");
        foreach (string path in Directory.EnumerateFiles($@"{Folders.DataPath}/ServerDatas"))
        {
            int start = Environment.OSVersion.Platform == PlatformID.Win32NT ? path.LastIndexOf('\\') + 1 : path.LastIndexOf('/') + 1;
            ulong guildId = ulong.Parse(path.AsSpan(start, path.Length - start - JsonFileEndingLength));

            ServerDataSemaphores[guildId] = new(1, 1);
            await ServerDataSemaphores[guildId].WaitAsync();
            try
            {
                await using FileStream stream = File.OpenRead(path);
                ServerDatas[guildId] = (await JsonSerializer.DeserializeAsync<GuildData>(stream, JsonOptions.Options))!;

                await Logger.Log($"Loaded ServerData for Guild with ID {guildId}", source: "DataLoad");
            }
            catch(Exception ex)
            {
                await Logger.Log($"Encrountered a critical error when attempting to load data for Guild with Id: {guildId}", Discord.LogSeverity.Critical, ex, source: "DataLoad");
                Environment.FailFast($"Encrountered a critical error when attempting to load data for Guild with Id: {guildId}");
            }
            finally
            {
                ServerDataSemaphores[guildId].Release();
            }
        }
    }

    public async Task SaveServerDatas()
    {
        await GlobalDataSemaphore.WaitAsync();
        
        try
        {
            foreach (ulong id in ServerDatas.Keys)
            {
                await SaveServerData(id);
            }
        }
        finally
        {
            GlobalDataSemaphore.Release();
        }
    }

    public async Task SaveServerData(ulong serverId)
    {
        await SaveServerData(serverId, ServerDatas[serverId]);
    }

    public async Task SaveServerData(ulong serverId, GuildData data)
    {
        await ServerDataSemaphores[serverId].WaitAsync();
        try
        {
            await using FileStream stream = File.Create($@"{Folders.DataPath}/ServerDatas/{serverId}.json");
            await JsonSerializer.SerializeAsync(stream, data, JsonOptions.Options);
        }
        finally
        {
            ServerDataSemaphores[serverId].Release();
        }

        await Logger.Log($"Saved server data for server with ID: {serverId}", source: "DataSave");
    }

    public async Task BackupAllData()
    {
        string serverDatasFolder = Path.Combine(Folders.DataPath, "ServerDatas");

        string backupFolder = Path.Combine(Folders.DataPath, "Backups");
        string serverBackupFolder = Path.Combine(serverDatasFolder, "Backups");

        Directory.CreateDirectory(serverBackupFolder);
        Directory.CreateDirectory(backupFolder);

        await SaveAll();

        await GlobalDataSemaphore.WaitAsync();
        try
        {
            string sourceFileName = Path.Combine(Folders.DataPath, nameof(UserService) + ".json");
            string destFileName = Path.Combine(backupFolder, $"{nameof(UserService)}_{Ulid.NewUlid()}.json");

            await BackupFile(sourceFileName, destFileName).ConfigureAwait(false);
        }
        finally
        {
            GlobalDataSemaphore.Release();
        }

        foreach (ulong guildId in ServerDatas.Keys)
        {
            await ServerDataSemaphores[guildId].WaitAsync();
            try
            {
                string sourceFileName = Path.Combine(serverDatasFolder, $"{guildId}.json");
                string destFileName = Path.Combine(serverBackupFolder, $"{guildId}_{Ulid.NewUlid()}.json");
                
                await BackupFile(sourceFileName, destFileName).ConfigureAwait(false);
            }
            finally
            {
                ServerDataSemaphores[guildId].Release();
            }
        }
    }

    private async Task BackupFile(string sourceFileName, string destFileName)
    {
        if (!File.Exists(sourceFileName))
        {
            await Logger.LogWarning($"Tried to create a backup for {sourceFileName}. But the file didn't exist.", "Backups");
            return;
        }

        File.Copy(sourceFileName, destFileName);

        await Logger.LogWarning($"Created a backup for {sourceFileName} at {destFileName}.", "Backups");
    }
    #endregion

    void IServiceInitializable.InitService() => LoadAll().Wait();
}
