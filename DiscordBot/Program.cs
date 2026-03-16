using DataLayer;
using DataLayer.Components;
using DataLayer.Components.Json;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using DiscordBot.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace DiscordBot;

internal class Program
{
    private static ServiceProvider Provider { get; }

    public static IServiceProvider Services { get; }

    public static DiscordSocketConfig SocketConfig { get; } = new()
    {
        AlwaysDownloadDefaultStickers = false,
        AlwaysDownloadUsers = true,
        AlwaysResolveStickers = true,
        MessageCacheSize = 1024,

        GatewayIntents = GatewayIntents.GuildMembers | GatewayIntents.MessageContent | GatewayIntents.GuildMessages | GatewayIntents.AllUnprivileged & ~(GatewayIntents.GuildScheduledEvents | GatewayIntents.GuildInvites),
        LogLevel = LogSeverity.Info
    };

    static Program()
    {
        IServiceCollection descriptors = new ServiceCollection();

        descriptors.AddSingleton(SocketConfig);

        descriptors.AddSingleton(LoadLaunchVars());
        descriptors.AddSingleton<DiscordDbContext>();
        descriptors.AddSingleton<DiscordSocketClient>();

        descriptors.AddSingleton<ITimedTasksService, TimedTasksService>();

        descriptors.AddInitializeableSingleton<DiscordClientStartupHandler>();

        descriptors.AddSingleton<IMessageLoggingService, MessageLoggingService>();
        descriptors.AddSingleton<IGlobalUserService, DBUserService>();
        descriptors.AddSingleton<IReactionEmoteService, ReactionEmoteService>();
        descriptors.AddSingleton<IDBDiscordGuildService, DBDiscordGuildService>();
        descriptors.AddSingleton<IRandomImageService, RandomImageService>();
        descriptors.AddSingleton<IReactionRoleService, ReactionRoleService>();
        descriptors.AddSingleton<IGuildSettingsService, GuildSettingsService>();
        descriptors.AddSingleton<IBirthdayService, BirthdayService>();
        descriptors.AddSingleton<IShutdownService, ShutdownService>();
        descriptors.AddSingleton<IDiscordAuditLogService, DiscordAuditLogService>();
        descriptors.AddSingleton<ICommandInformationService, CommandInformationService>();

        descriptors.AddInitializeableSingleton<IDiscordClientLogger, DiscordClientLogger>();
        descriptors.AddInitializeableSingleton<IDiscordReactionsService, DiscordEventsService>();

        descriptors.AddSingletonAlsoAs<IDiscordClient, DiscordSocketClient>();

        Services = Provider = descriptors.BuildServiceProvider();

        InitializeServices();
    }

    private async static Task Main()
    {
        // Cause the provider to go through disposing when the application ends
        await using ServiceProvider provider = Provider;

        Task migrationTask = DoMigrations();

        DiscordSocketClient client = Provider.GetRequiredService<DiscordSocketClient>();
        LaunchVars launchVars = Provider.GetRequiredService<LaunchVars>();

        await migrationTask;

        await client.LoginAsync(TokenType.Bot, launchVars.Token).ConfigureAwait(false);
        await client.StartAsync().ConfigureAwait(false);

        await Provider.GetRequiredService<IShutdownService>().ShutdownTask;

        await client.StopAsync();
        await client.LogoutAsync();
    }

    private static async Task DoMigrations()
    {
        DiscordDbContext context = Provider.GetRequiredService<DiscordDbContext>();
        string[] pendingMigrations = [.. context.Database.GetPendingMigrations()];

        if (pendingMigrations.Length != 0)
        {
            await Console.Out.WriteLineAsync($"Found and applying migrations to database: [{string.Join(", ", pendingMigrations)}].");
        }

        await context.Database.MigrateAsync();
    }

    private static LaunchVars LoadLaunchVars()
    {
        Directory.CreateDirectory($@"{FolderHelper.DataPath}/");

        try
        {
            using FileStream stream = File.OpenRead($@"{FolderHelper.DataPath}/launchSettings.json");
            return JsonSerializer.Deserialize<LaunchVars>(stream, JsonOptions.Options) ?? throw new JsonException();
        }
        catch(FileNotFoundException)
        {
            Console.WriteLine("Please enter the token to be used with the bot.");
            string token = Console.ReadLine() ?? string.Empty;

            Console.WriteLine("Please enter the application name to be used with the bot.");
            string applicationName = Console.ReadLine() ?? string.Empty;

            Console.WriteLine("Please enter the id of the management server to be used with the bot.");
            if (!ulong.TryParse(Console.ReadLine(), out ulong managementServerId))
            {
                Console.WriteLine("The Id you've entered could not be parsed to a ulong. The launchsettings file was not created.");
                Environment.Exit(0);
                return null;
            }

            using FileStream stream = File.Create($@"{FolderHelper.DataPath}/launchSettings.json");

            LaunchVars launchVars = new()
            {
                Token = token,
                ApplicationName = applicationName,
                ManagementServer = managementServerId
            };

            Console.WriteLine("Launchsettings file was created. Launching bot...");
            JsonSerializer.Serialize(stream, launchVars, JsonOptions.Options);
            return launchVars;
        }
    }

    private static void InitializeServices()
    {
        foreach (IServiceInitializable item in Services.GetServices<IServiceInitializable>()) item.InitService();
    }
}
