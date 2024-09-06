using DataLayer.Components;
using DataLayer.Model;
using DiscordBot.Properties;
using System.Diagnostics;
using System.Reflection;
using System.Resources;
using System.Text.Json;

namespace DiscordBot;

internal class Program
{
    private const int jsonFileEndingLength = 5;

    private async static Task Main()
    {
        await using DiscordClient client = DiscordClient.Client;

        foreach (string path in Directory.EnumerateFiles(@"..\..\..\..\ServerDatas"))
        {
            int start = path.LastIndexOf('\\') + 1;
            ulong id = ulong.Parse(path.AsSpan(start, path.Length - start - jsonFileEndingLength));
            await using FileStream stream = File.OpenRead(path);
            ActiveServerDatas.ServerDatas[id] = await JsonSerializer.DeserializeAsync<ServerData>(stream, JsonOptions.Options);

            await Logger.Log($"Loaded ServerData for Guild with ID {id}", Discord.LogSeverity.Info);
        }

        await client.LoginAsync();
        await client.StartAsync();
        await Console.Out.WriteLineAsync($"Created a log file at: {Logger.Instance.CurrentLogFilePath}");


        await Task.Delay(-1);
    }
}
