using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot;

internal class Program
{
    private static IServiceProvider Services { get; }

    static Program()
    {
        IServiceCollection descriptors = new ServiceCollection();

        descriptors.AddSingleton(DiscordClient.SocketConfig);
        descriptors.AddSingleton<DiscordSocketClient>();

        descriptors.AddSingletonAlsoAs<IDiscordClient, DiscordSocketClient>();

        Services = descriptors.BuildServiceProvider();
    }

    private async static Task Main()
    {
        Task launchVarLoading = ActiveData.LoadLaunchVars();

        DiscordSocketClient client = Services.GetRequiredService<DiscordSocketClient>();

        client.Log += async (msg) =>
        {
            await Task.CompletedTask;
            Console.WriteLine(msg);
        };

        await launchVarLoading.ConfigureAwait(false);
        await client.LoginAsync(TokenType.Bot, ActiveData.LaunchVars.Token).ConfigureAwait(false);
        await client.StartAsync().ConfigureAwait(false);

        //await using DiscordClient client = DiscordClient.Client;
        //await ActiveData.LoadAll();
        //await client.LoginAsync();
        //await client.StartAsync();
        //await Console.Out.WriteLineAsync($"Created a log file at: {Logger.Instance.CurrentLogFilePath}");

        await Task.Delay(-1);
    }
}
