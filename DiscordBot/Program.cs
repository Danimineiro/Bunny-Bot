using DataLayer;
using DataLayer.Components.Json;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Components.Services.Guild.Management;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using DiscordBot.Services;
using DiscordBot.SlashCommands.SimpleCommands;
using DiscordBot.SlashCommands.SubCommands.Birthdays;
using DiscordBot.SlashCommands.SubCommands.Developer;
using DiscordBot.SlashCommands.SubCommands.GlobalEmotes;
using DiscordBot.SlashCommands.SubCommands.Images;
using DiscordBot.SlashCommands.SubCommands.ReactionRoles;
using DiscordBot.SlashCommands.SubCommands.Settings.AuditingSettings;
using DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;
using DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;
using DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;
using DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.ObjectPool;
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
        IServiceCollection descriptors = new ServiceCollection()
            .AddSingleton(SocketConfig)
            .AddSingleton(LoadLaunchVars())
            .AddSingleton<DiscordDbContext>()
            .AddSingleton<DiscordSocketClient>()

            .AddSingleton<ITimedTasksService, TimedTasksService>()
            .AddSingleton<IMessageLoggingService, MessageLoggingService>()
            .AddSingleton<IGlobalUserService, DBUserService>()
            .AddSingleton<IReactionEmoteService, ReactionEmoteService>()
            .AddSingleton<IDBDiscordGuildService, DBDiscordGuildService>()
            .AddSingleton<IRandomImageService, RandomImageService>()
            .AddSingleton<IReactionRoleService, ReactionRoleService>()
            .AddSingleton<IGuildSettingsService, GuildSettingsService>()
            .AddSingleton<IBirthdayService, BirthdayService>()
            .AddSingleton<IShutdownService, ShutdownService>()
            .AddSingleton<IDiscordAuditLogService, DiscordAuditLogService>()
            .AddSingleton<ICommandInformationService, CommandInformationService>()
            
            .AddTransient<IUserLogService, UserLogService>()

            .AddInitializeableSingleton<DiscordClientStartupHandler>()
            .AddInitializeableSingleton<IDiscordClientLogger, DiscordClientLogger>()
            .AddInitializeableSingleton<IDiscordReactionsService, DiscordEventsService>()
            .AddInitializeableSingleton<ICommandHandlingService, CommandHandlingService>()
            .AddInitializeableSingleton<IAddBirthdayMenuHandler, AddBirthdayMenuHandler>()

            .AddSingleton<ObjectPoolProvider, DefaultObjectPoolProvider>()
            .AddSingleton(serviceProvider =>
            {
                ObjectPoolProvider provider = serviceProvider.GetRequiredService<ObjectPoolProvider>();
                StringBuilderPooledObjectPolicy policy = new();
                return provider.Create(policy);
            })

            .AddKeyedTransientCommand<ZZ_TestCommand>()
            .AddKeyedTransientCommand<ZZ_Shutdown>()
            .AddKeyedTransientCommand<ZZ_RebuildCommands>()
            .AddKeyedTransientCommand<InitializeServer>()
            .AddKeyedTransientCommand<BunnyImage>()
            .AddKeyedTransientCommand<RetrieveAllLogs>()
            .AddKeyedTransientCommand<RetrieveLogsInRange>()
            .AddKeyedTransientCommand<AddEmote>()
            .AddKeyedTransientCommand<ListEmotes>()
            .AddKeyedTransientCommand<AddBirthday>()
            .AddKeyedTransientCommand<NextBirthdays>()
            .AddKeyedTransientCommand<RemoveBirthday>()
            .AddKeyedTransientCommand<ViewOtherBirthday>()
            .AddKeyedTransientCommand<ViewOwnBirthday>()
            .AddKeyedTransientCommand<AddRandomImage>()
            .AddKeyedTransientCommand<RemoveImage>()
            .AddKeyedTransientCommand<AddReactionRoleMessage>()
            .AddKeyedTransientCommand<ClearReactionRoleMessage>()
            .AddKeyedTransientCommand<ListReactionRoleMessages>()
            .AddKeyedTransientCommand<RemoveReactionRoleMessage>()
            .AddKeyedTransientCommand<SetAuditingChannel>()
            .AddKeyedTransientCommand<ToggleAuditing>()
            .AddKeyedTransientCommand<DisableAutoRemove>()
            .AddKeyedTransientCommand<EnableAutoRemove>()
            .AddKeyedTransientCommand<StatusAutoRemove>()
            .AddKeyedTransientCommand<BirthdaySettingsCommandManager>()
            .AddKeyedTransientCommand<ForcePostNow>()
            .AddKeyedTransientCommand<RemoveUserBirthday>()
            .AddKeyedTransientCommand<SetBirthdayChannel>()
            .AddKeyedTransientCommand<SetBirthdayRole>()
            .AddKeyedTransientCommand<SetPostTime>()
            .AddKeyedTransientCommand<TestEmbed>()
            .AddKeyedTransientCommand<SetLoggingParms>()
            .AddKeyedTransientCommand<ShowTimeSettings>()
            .AddKeyedTransientCommand<TimeoffsetSetting>()
            .AddKeyedTransientCommand<ToggleLogging>()
            .AddKeyedTransientCommand<AddChannelDependencyCommand>()
            .AddKeyedTransientCommand<AddDependencyToRoleCommand>()
            .AddKeyedTransientCommand<DeleteDependenciesCommand>()
            .AddKeyedTransientCommand<ListDependenciesCommand>()
            .AddKeyedTransientCommand<RemoveDependencyFromRoleCommand>()
            .AddKeyedTransientCommand<SlashCommands.SimpleCommands.Timeout>()

            .AddKeyedSingletonCommand<Raffles>()
            .AddKeyedSingletonCommand<ManageAutoRemove>()
            .AddKeyedSingletonCommand<LoggingAutoRemove>()

            .AddSingletonAlsoAs<IDiscordClient, DiscordSocketClient>();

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
        catch (FileNotFoundException)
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
