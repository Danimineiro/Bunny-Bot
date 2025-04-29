using DataLayer.Components.Json;
using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace DataLayer.Components;

public class ServerDataService
{
    private const int JsonFileEndingLength = 5;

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

    #region Loading/Saving
    public async static Task LoadAll(IDiscordClientLogger logger)
    {
        await LoadServerDatas(logger);
    }

    public async static Task SaveAll(IDiscordClientLogger logger)
    {
        await SaveServerDatas(logger);
    }

    public async static Task LoadServerDatas(IDiscordClientLogger logger)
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

                await logger.Log($"Loaded ServerData for Guild with ID {serverID}", source: "DataLoad");
            }
            finally
            {
                ServerDataSemaphores[serverID].Release();
            }
        }
    }

    public async static Task SaveServerDatas(IDiscordClientLogger logger)
    {
        foreach (ulong id in ServerDatas.Keys)
        {
            await SaveServerData(id, logger);
        }
    }

    public async static Task SaveServerData(ulong serverID, IDiscordClientLogger logger) => await SaveServerData(ServerDatas[serverID], logger);

    public async static Task SaveServerData(ServerData data, IDiscordClientLogger logger)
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

        await logger.Log($"Saved server data for server with ID: {serverID}", source: "DataSave");
    }

    public async static Task BackupAllData(IDiscordClientLogger logger)
    {
        Directory.CreateDirectory($@"{Folders.DataPath}/ServerDatas/Backups");
        Directory.CreateDirectory($@"{Folders.DataPath}/Backups/");

        await SaveAll(logger);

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
