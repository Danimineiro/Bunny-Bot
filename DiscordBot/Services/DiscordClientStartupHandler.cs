using DataLayer.Components.Services;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using DiscordBot.TimedActions;
using System.Reflection;
using System.Text;

namespace DiscordBot.Services;

public class DiscordClientStartupHandler(DiscordSocketClient client, IDiscordClientLogger logger, ITimedTasksService timedTasksService) : IServiceInitializable
{
    private DiscordSocketClient SocketClient { get; } = client;
    private IDiscordClientLogger Logger { get; } = logger;
    private ITimedTasksService TimedTasksService { get; } = timedTasksService;
    private SemaphoreSlim Semaphore { get; } = new(1, 1);

    private static bool TimedTasksInitializedOnce
    {
        get;
        set
        {
            if (field) return;
            field = value;
        }
    }

    void IServiceInitializable.InitService()
    {
        SocketClient.Ready += OnSocketClientReady;
    }

    private async Task OnSocketClientReady()
    {
        await Semaphore.WaitAsync();

        try
        {
            if (TimedTasksInitializedOnce)
            {
                await Logger.LogInformation("Initialization was skipped, because it was previously already completed.", "Startup");
                return;
            }

            Task[] startupTasks =
            [
                InstanceTimedTasks(),
                DownloadMembers()
            ];

            await Task.WhenAll(startupTasks);
        }
        finally
        {
            TimedTasksInitializedOnce = true;
            Semaphore.Release();
        }
    }

    private async Task DownloadMembers()
    {
        StringBuilder logBuilder = new();
        foreach (ulong id in SocketClient.Guilds.Select(guild => guild.Id))
        {
            logBuilder.AppendLine($"Downloading Users for guild: {id}");
            SocketGuild guild = SocketClient.GetGuild(id);

            if (guild == null) continue;

            guild.DownloadUsersAsync().RunAsync(ex => Logger.LogError(ex, $"An error occured when downloading guild members for guild with id: {id}.", "Startup"));
        }

        await Logger.Log(logBuilder, source: "DCClient");
    }

    private async Task InstanceTimedTasks()
    {
        Type[] types = Assembly.GetExecutingAssembly().GetTypes();

        List<TimedTask> timedTasksList = [];
        StringBuilder logBuilder = new();

        int typeCount = types.Length;
        for (int i = 0; i < typeCount; i++)
        {
            Type type = types[i];
            MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            foreach (MethodInfo method in methods)
            {
                if (method.GetCustomAttribute<TaskRunner>() is not TaskRunner runner) continue;

                TimeSpan nextTrigger = TimeSpan.FromTicks(DateTimeOffset.Now.Ticks);
                if (!runner.RunAfterStartup) nextTrigger += runner.Time;
                timedTasksList.Add(new(runner.TaskName, nextTrigger, runner.Time, method.InvokeAsync));

                logBuilder.AppendLine($"Added timed task from method: {method.DeclaringType?.ToString() ?? "UnknownDeclaringType"}.{method.Name}.{(runner.RunAfterStartup ? "\nAlso running it after startup." : "")}");
            }
        }

        await Logger.Log(logBuilder, source: "TimedTasks").ConfigureAwait(false);
        await TimedTasksService.RegisterTimedTasks(timedTasksList).ConfigureAwait(false);
    }
}
