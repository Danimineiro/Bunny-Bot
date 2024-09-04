using DataLayer.Components;
using DiscordBot.Properties;
using System.Diagnostics;
using System.Reflection;
using System.Resources;

namespace DiscordBot;

internal class Program
{
    private async static Task Main()
    {
        await using DiscordClient client = DiscordClient.Client;
        await client.LoginAsync();
        await client.StartAsync();
        await Console.Out.WriteLineAsync($"Created a log file at: {Logger.Instance.CurrentLogFilePath}");

        await Task.Delay(-1);
    }
}
