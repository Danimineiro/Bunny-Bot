using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot;

internal class Program
{
    public static IServiceProvider Services { get; }

    public static DiscordSocketConfig SocketConfig { get; } = new()
    {
        AlwaysDownloadDefaultStickers = false,
        AlwaysDownloadUsers = true,
        AlwaysResolveStickers = true,
        //MessageCacheSize = 32,
        GatewayIntents = GatewayIntents.GuildMembers | GatewayIntents.AllUnprivileged & ~(GatewayIntents.GuildScheduledEvents | GatewayIntents.GuildInvites),
        LogLevel = LogSeverity.Info
    };

    static Program()
    {
        IServiceCollection descriptors = new ServiceCollection();

        descriptors.AddSingleton(SocketConfig);
        descriptors.AddSingleton<DiscordSocketClient>();

        descriptors.AddInitializeableSingleton<IDiscordClientLogger, DiscordClientLogger>();

        descriptors.AddSingletonAlsoAs<IDiscordClient, DiscordSocketClient>();

        Services = descriptors.BuildServiceProvider();
        
        InitializeServices();
    }

    private static void InitializeServices()
    {
        foreach (IServiceInitializable item in Services.GetServices<IServiceInitializable>()) item.InitService();
    }

    private async static Task Main()
    {
        Task launchVarLoading = ActiveData.LoadLaunchVars();

        DiscordSocketClient client = Services.GetRequiredService<DiscordSocketClient>();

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
