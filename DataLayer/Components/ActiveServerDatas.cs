using DataLayer.Model;
using DataLayer.Model.ServiceModules;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DataLayer.Components
{
    public static class ActiveServerDatas
    {
        private const int JsonFileEndingLength = 5;
        private const string DataPath = @"..\..\..\..\ServerDatas";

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

        public async static Task LoadServerDatas()
        {
            foreach (string path in Directory.EnumerateFiles(DataPath))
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
}
