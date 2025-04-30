using DataLayer.Components;
using DataLayer.Components.Json;
using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using Discord.WebSocket;
using DiscordBot.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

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
        descriptors.AddSingleton(LoadLaunchVars());
        descriptors.AddSingleton<DiscordSocketClient>();

        descriptors.AddSingleton<ITimedTasksService, TimedTasksService>();

        descriptors.AddInitializeableSingleton<DiscordClientStartupHandler>();

        descriptors.AddInitializeableSingleton<IGlobalUserService, UserService>();
        descriptors.AddInitializeableSingleton<IServerDataService, ServerDataService>();
        descriptors.AddInitializeableSingleton<IDiscordClientLogger, DiscordClientLogger>();
        descriptors.AddInitializeableSingleton<IDiscordReactionsService, DiscordEventsService>();

        descriptors.AddSingletonAlsoAs<IDiscordClient, DiscordSocketClient>();

        Services = descriptors.BuildServiceProvider();
        
        InitializeServices();
    }

    private async static Task Main()
    {
        DiscordSocketClient client = Services.GetRequiredService<DiscordSocketClient>();
        LaunchVars launchVars = Services.GetRequiredService<LaunchVars>();

        await client.LoginAsync(TokenType.Bot, launchVars.Token).ConfigureAwait(false);
        await client.StartAsync().ConfigureAwait(false);

        IGlobalUserService userService = Services.GetRequiredService<IGlobalUserService>();
        DiscordUser[] users = userService.DiscordUsers;

        using GuildContext guildContext = new();

        guildContext.Add(new DiscordGuild() { GuildId = 1999 });
        await guildContext.SaveChangesAsync();

        DiscordGuild guild = await guildContext.DiscordGuilds.FirstAsync();

        await Console.Out.WriteLineAsync($"Database path: {guildContext.DbPath}");

        foreach(DiscordUser user in users)
        {
            guildContext.Add(new DiscordUserTest() { UserId = user.UserID });
        }

        await guildContext.SaveChangesAsync();

        foreach (DiscordUser user in users)
        {
            DiscordUserTest testUser = await guildContext.DiscordUsers.FirstAsync(user => user.UserId == user.UserId);

            foreach ((ulong guildId, ServicePresence presence) in user.ServicePresencePerServer)
            {
                guildContext.Add(new GuildServicePresence() { Guild = guild, ServicePresence = presence, DiscordUser = testUser });
            }
        }

        await guildContext.SaveChangesAsync();


        //await using DiscordClient client = DiscordClient.Client;
        //await ActiveData.LoadAll();
        //await client.LoginAsync();
        //await client.StartAsync();
        //await Console.Out.WriteLineAsync($"Created a log file at: {Logger.Instance.CurrentLogFilePath}");

        await Task.Delay(-1);
    }

    public static LaunchVars LoadLaunchVars()
    {
        Directory.CreateDirectory($@"{Folders.DataPath}/");
        using FileStream stream = File.OpenRead($@"{Folders.DataPath}/launchSettings.json");
        return JsonSerializer.Deserialize<LaunchVars>(stream, JsonOptions.Options) ?? throw new JsonException();
    }

    private static void InitializeServices()
    {
        foreach (IServiceInitializable item in Services.GetServices<IServiceInitializable>()) item.InitService();
    }
}
