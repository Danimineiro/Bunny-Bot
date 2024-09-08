using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.GlobalData.GlobalEmotes;
using DataLayer.Model.ServiceModules;
using Discord;
using Discord.Rest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DataLayer.Components;

public static class ActiveDatas
{
    private const int JsonFileEndingLength = 5;
    private const string DataPath = @"..\..\..\..\Data";

    public static GlobalData GlobalData { get; set; } = new();

    public static Emote RandomEmote(EmoteType type) => Emote.Parse(GlobalData.ReactionEmoteData.RandomEmote(type).EmoteString);

    private static Dictionary<ulong, ServerData> ServerDatas { get; } = [];

    public static Dictionary<ulong, ServerData>.KeyCollection ServerIDs => ServerDatas.Keys;

    public static void SetServer(ulong serverID, ServerData data)
    {
        ServerDatas[serverID] = data;
    }

    public static ServerData GetServer(ulong serverID)
    {
        if (!ServerDatas.TryGetValue(serverID, out ServerData data)) throw new KeyNotFoundException("There was no server found to operate this action on. Try using /init_server");
        return data;
    }

    public async static ValueTask LoadAll()
    {
        await LoadGlobalData();
        await LoadServerDatas();
    }

    public async static ValueTask SaveAll()
    {
        await SaveGlobalData();
        await SaveServerDatas();
    }

    public async static ValueTask LoadGlobalData()
    {
        await using FileStream stream = File.OpenRead($@"{DataPath}\GlobalData.json");

        if ((GlobalData = (await JsonSerializer.DeserializeAsync<GlobalData>(stream, JsonOptions.Options))!) != null)
        {
            await Logger.Log("To prevent saving broken data, the server shut down.", LogSeverity.Critical);
            Environment.FailFast("To prevent saving broken data, the server shut down.");
            return;
        }

        await Logger.Log($"Loaded GlobalData successfully", source: "DataLoad");
    }

    public async static ValueTask SaveGlobalData()
    {
        await using FileStream stream = File.Create($@"{DataPath}\GlobalData.json");
        await JsonSerializer.SerializeAsync(stream, GlobalData, JsonOptions.Options);
        await Logger.Log($"Saved GlobalData successfully", source: "DataLoad");
    }

    public async static ValueTask LoadServerDatas()
    {
        foreach (string path in Directory.EnumerateFiles($@"{DataPath}\ServerDatas"))
        {
            int start = path.LastIndexOf('\\') + 1;
            ulong serverID = ulong.Parse(path.AsSpan(start, path.Length - start - JsonFileEndingLength));
            await using FileStream stream = File.OpenRead(path);
            ServerDatas[serverID] = await JsonSerializer.DeserializeAsync<ServerData>(stream, JsonOptions.Options);

            await Logger.Log($"Loaded ServerData for Guild with ID {serverID}", source: "DataLoad");
        }
    }

    public async static ValueTask SaveServerDatas()
    {
        foreach(ulong id in ServerDatas.Keys)
        {
            await SaveServerData(id);
        }
    }

    public static ValueTask SaveServerData(ulong serverID) => SaveServerData(ServerDatas[serverID]);

    public async static ValueTask SaveServerData(ServerData data)
    {
        ulong serverID = data.ServerID;
        await using FileStream stream = File.Create($"{DataPath}\\{serverID}.json");
        await JsonSerializer.SerializeAsync(stream, data, JsonOptions.Options);
        await Logger.Log($"Saved server data for server with ID: {serverID}", source: "DataSave");
    }
}
