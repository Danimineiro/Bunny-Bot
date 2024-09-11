using DataLayer.Components;

namespace DiscordBot;

internal class Program
{
    private async static Task Main()
    {
        await using DiscordClient client = DiscordClient.Client;
        await ActiveData.LoadAll();
        await client.LoginAsync();
        await client.StartAsync();
        await Console.Out.WriteLineAsync($"Created a log file at: {Logger.Instance.CurrentLogFilePath}");

        await Task.Delay(-1);
    }
}
