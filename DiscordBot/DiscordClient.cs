using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;
using Discord.WebSocket;
using DiscordBot.SlashCommands;
using DiscordBot.TimedActions;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Reflection;
using System.Text;

namespace DiscordBot;

public sealed class DiscordClient : IDisposable, IAsyncDisposable
{
    private static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    private static (TimeSpan nextTrigger, TimeSpan interval, Func<Task>)[] timedTasks = [];
    
    public static DiscordSocketConfig SocketConfig { get; } = new()
    {
        AlwaysDownloadDefaultStickers = false,
        AlwaysDownloadUsers = true,
        AlwaysResolveStickers = true,
        //MessageCacheSize = 32,
        GatewayIntents = GatewayIntents.GuildMembers | GatewayIntents.AllUnprivileged & ~(GatewayIntents.GuildScheduledEvents | GatewayIntents.GuildInvites),
        LogLevel = LogSeverity.Info
    };

    public static DiscordClient Client { get; private set; } = new();

    public DiscordSocketClient SocketClient { get; }

    public static Timer Timer { get; } = new(TimerCallBackMethod);

    private async static void TimerCallBackMethod(object? _)
    {
        try
        {
            TimeSpan currentTime = TimeSpan.FromTicks(DateTimeOffset.Now.Ticks);
            for (int index = 0; index < timedTasks.Length; index++)
            {
                (TimeSpan nextTrigger, TimeSpan interval, Func<Task> value) = timedTasks[index];
                if (currentTime <= nextTrigger) continue;
                nextTrigger += interval;
                timedTasks[index] = (nextTrigger, interval, value);

                try
                {
                    await value.Invoke().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    await DiscordClientLogger.Log("A timed task failed.", LogSeverity.Critical, ex, "TimedTasks");
                }
            }
        }
        catch (Exception ex)
        {
            await DiscordClientLogger.Log("The timed tasks execution failed catastrophically.", LogSeverity.Critical, ex, "TimedTasks");
        }
    }

    private DiscordClient()
    {
        SocketClient = new(SocketConfig);

        SocketClient.Ready += OnSocketClientReady;
        SocketClient.ReactionAdded += ReactionAdded;
        SocketClient.ReactionRemoved += ReactionRemoved;
        SocketClient.ReactionsCleared += ReactionsCleared;
        SocketClient.ReactionsRemovedForEmote += ReactionsRemovedForEmote;
        SocketClient.GuildMembersDownloaded += GuildMembersDownloaded;
    }

    #region Reactions
    private async Task ReactionAdded(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments, SocketReaction socketArguments)
    {
        await AddOrRemoveRole(messageArguments, channelArguments, socketArguments, true);
    }

    private async Task ReactionRemoved(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments, SocketReaction socketArguments)
    {
        await AddOrRemoveRole(messageArguments, channelArguments, socketArguments, false);
    }

    private async Task AddOrRemoveRole(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments, SocketReaction socketArguments, bool addRole)
    {
        if (await messageArguments.GetOrDownloadAsync() is not { Id: ulong messageID }) return;
        if (await channelArguments.GetOrDownloadAsync() is not ITextChannel { Id: ulong channelID, Guild.Id: ulong guildID}) return;

        BigInteger reactionKey = ReactionRoleModule.GetBigInt(channelID, messageID);
        if (!ActiveData.GetGuildData(guildID).ReactionRoleModule.ReactionRoleMessages.TryGetValue(reactionKey, out ReactionRoleMessage message)) return;

        string key = socketArguments.Emote switch
        {
            Emote emote => emote.ToString(),
            Emoji emoji => emoji.Name,
            _ => string.Empty
        };

        if (!message.EmojiRoleDic.TryGetValue(key, out ulong roleID)) return;

        SocketGuild guild = SocketClient.GetGuild(guildID);
        SocketGuildUser user = guild.GetUser(socketArguments.UserId);

        if (user.IsBot) return;
        if (addRole)
        {
            await DiscordClientLogger.Log($"Added role of ID: {roleID} to user of id {user.Id}", source: "Reactions");
            await user.AddRoleAsync(guild.GetRole(roleID));
            return;
        }

        await DiscordClientLogger.Log($"Removed role of ID: {roleID} to user of id {user.Id}", source: "Reactions");
        SocketRole role = guild.GetRole(roleID);
        await user.RemoveRoleAsync(role);
    }

    private static async Task ReactionsCleared(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        await DiscordClientLogger.Log($"Reactions cleared", source: "Reactions");
    }

    private static async Task ReactionsRemovedForEmote(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments, IEmote emote)
    {
        await DiscordClientLogger.Log($"Reactions removed for emote", source: "Reactions");
    }
    #endregion

    #region Helpers
    public static SocketGuildUser BotUserInGuild(ulong guildID) => GetSocketGuild(guildID).CurrentUser;

    public static SocketGuild GetSocketGuild(ulong guildID) => Client.SocketClient.GetGuild(guildID);

    public static void SetupOrReset()
    {
        Client?.Dispose();
        Client = new();
    }

    public async static ValueTask SetupOrResetAsync()
    {
        await Client.DisposeAsync();
        Client = new();
    }

    public Task LoginAsync() => SocketClient.LoginAsync(TokenType.Bot, ActiveData.LaunchVars.Token);

    public Task StartAsync() => SocketClient.StartAsync();

    public void Dispose() => SocketClient.Dispose();

    public ValueTask DisposeAsync() => SocketClient.DisposeAsync();
    #endregion

    #region OnReady
    private async Task OnSocketClientReady()
    {
        Task[] startupTasks =
        [
            InstanceCommandHandlers(),
            DownloadMembers()
        ];

        await Task.WhenAll(startupTasks);

        //Starts timer with an interval of one second
        Timer.Change(TimeSpan.Zero, new TimeSpan(0, 0, 1));
    }

    private async Task InstanceCommandHandlers()
    {
        Type[] types = Assembly.GetExecutingAssembly().GetTypes();
        Type interfaceType = typeof(ICommandHandler);

        List<(TimeSpan nextTrigger, TimeSpan interval, Func<Task>)> timedTasksList = [];
        StringBuilder logBuilder = new();

        int typeCount = types.Length;
        for (int i = 0; i < typeCount; i++)
        {
            Type type = types[i];
            MethodInfo[] methods = type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            foreach (MethodInfo method in methods)
            {
                if (method.GetCustomAttribute<TaskRunner>() is not TaskRunner runner) continue;

                TimeSpan nextTrigger = runner.Time + TimeSpan.FromTicks(DateTimeOffset.Now.Ticks);
                timedTasksList.Add((nextTrigger, runner.Time, method.InvokeAsync));

                if (runner.RunOnStartup) await method.InvokeAsync();

                logBuilder.AppendLine($"Added timed task from method: {method.DeclaringType?.ToString() ?? "UnknownDeclaringType"}.{method.Name}.{(runner.RunOnStartup ? "\nAlso ran it on startup." : "")}");
            }

            if (!TryGetICommandHandler(interfaceType, type, out ICommandHandler? handler)) continue;

            SocketClient.SlashCommandExecuted += handler.ExecuteCommand;
            logBuilder.AppendLine($"Instanced ICommandHandler with name: {handler.CommandName}");
        }

        await DiscordClientLogger.Log(logBuilder, source: "CMDLinker");
        timedTasks = [.. timedTasksList];
    }

    private static bool TryGetICommandHandler(Type interfaceType, Type type, [NotNullWhen(true)] out ICommandHandler? handle)
    {
        handle = null;
        if (!interfaceType.IsAssignableFrom(type) || type.IsInterface || type.IsAbstract) return false;
        return (handle = Activator.CreateInstance(type) as ICommandHandler) != null;
    }

    private async Task DownloadMembers()
    {
        StringBuilder logBuilder = new();
        foreach (ulong id in ActiveData.LoadedServerIDs)
        {
            logBuilder.AppendLine($"Downloading Users for guild: {id}");
            SocketGuild guild = SocketClient.GetGuild(id);

            if (guild == null) continue;
            await guild.DownloadUsersAsync();
        }

        await DiscordClientLogger.Log(logBuilder, source: "DCClient");
    }

    private async Task GuildMembersDownloaded(SocketGuild arg)
    {
        await DiscordClientLogger.Log($"Downloaded Users", source: "DCClient");

        if (!ActiveData.TryGetGuildData(arg.Id, out ServerData? data)) return;

        await foreach (IReadOnlyCollection<IGuildUser>? collection in arg.GetUsersAsync().ConfigureAwait(false))
        {
            if (collection == null) continue;

            foreach (IGuildUser guildUser in collection)
            {
                ActiveData.GlobalData.UserDatas.UpdateUserLastSeen(guildUser.Id);
                if (data.BirthdayModule.MissingUsers.TryRemove(guildUser.Id, out _)) 
                {
                    await DiscordClientLogger.Log("Removed missing user mark from birthdaymodule", source: "DCClient");
                }
            }
        }

        await ActiveData.SaveGlobalData(DiscordClientLogger);
    }
    #endregion
}
