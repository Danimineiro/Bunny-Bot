using DataLayer;
using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using DiscordBot.SlashCommands;
using DiscordBot.TimedActions;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text;

namespace DiscordBot.Services;
public class DiscordClientStartupHandler(DiscordSocketClient client, IDBDiscordGuildService serverDataService, IDiscordClientLogger logger, ITimedTasksService timedTasksService) : IServiceInitializable
{
    private DiscordSocketClient SocketClient { get; } = client;
    private IDiscordClientLogger DiscordClientLogger { get; } = logger;
    private ITimedTasksService TimedTasksService { get; } = timedTasksService;
    private IDBDiscordGuildService GuildService { get; } = serverDataService;

    void IServiceInitializable.InitService()
    {
        SocketClient.Ready += OnSocketClientReady;
    }

    private async Task OnSocketClientReady()
    {
        Task[] startupTasks =
        [
            InstanceCommandHandlers(),
            DownloadMembers()
        ];

        await Task.WhenAll(startupTasks);
    }

    private async Task DownloadMembers()
    {
        StringBuilder logBuilder = new();
        foreach (ulong id in SocketClient.Guilds.Select(guild => guild.Id))
        {
            logBuilder.AppendLine($"Downloading Users for guild: {id}");
            SocketGuild guild = SocketClient.GetGuild(id);

            if (guild == null) continue;
            await guild.DownloadUsersAsync();
        }

        await DiscordClientLogger.Log(logBuilder, source: "DCClient");
    }

    private async Task InstanceCommandHandlers()
    {
        Type[] types = Assembly.GetExecutingAssembly().GetTypes();
        Type interfaceType = typeof(ICommandHandler);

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

                TimeSpan nextTrigger = runner.Time + TimeSpan.FromTicks(DateTimeOffset.Now.Ticks);
                timedTasksList.Add(new(runner.TaskName, nextTrigger, runner.Time, method.InvokeAsync));

                if (runner.RunOnStartup) await method.InvokeAsync();

                logBuilder.AppendLine($"Added timed task from method: {method.DeclaringType?.ToString() ?? "UnknownDeclaringType"}.{method.Name}.{(runner.RunOnStartup ? "\nAlso ran it on startup." : "")}");
            }

            if (!TryGetICommandHandler(interfaceType, type, out ICommandHandler? handler)) continue;

            SocketClient.SlashCommandExecuted += handler.ExecuteCommand;
            logBuilder.AppendLine($"Instanced ICommandHandler with name: {handler.CommandName}");
        }

        await DiscordClientLogger.Log(logBuilder, source: "CMDLinker").ConfigureAwait(false);
        await TimedTasksService.RegisterTimedTasks(timedTasksList).ConfigureAwait(false);
    }

    private static bool TryGetICommandHandler(Type interfaceType, Type type, [NotNullWhen(true)] out ICommandHandler? handle)
    {
        handle = null;
        if (!interfaceType.IsAssignableFrom(type) || type.IsInterface || type.IsAbstract) return false;
        return (handle = Activator.CreateInstance(type) as ICommandHandler) != null;
    }
}
