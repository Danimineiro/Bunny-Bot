using DataLayer.Components;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;
using Discord.WebSocket;
using DiscordBot.SlashCommands;
using DiscordBot.TimedActions;
using System.Numerics;
using System.Reflection;

namespace DiscordBot;

public sealed class DiscordClient : IDisposable, IAsyncDisposable
{
    public delegate void ExecuteTimedTasksHandler();
    public static event ExecuteTimedTasksHandler? OnTimedTasks;

    private static TimeSpan readyFinishedAt = TimeSpan.FromTicks(DateTimeOffset.Now.Ticks);
    private static (TimeSpan nextTrigger, TimeSpan interval, ExecuteTimedTasksHandler)[] timedTasks = [];
    
    public static DiscordSocketConfig SocketConfig { get; } = new()
    {
        AlwaysDownloadDefaultStickers = true,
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
                (TimeSpan nextTrigger, TimeSpan interval, ExecuteTimedTasksHandler value) = timedTasks[index];
                if (currentTime <= nextTrigger) continue;

                try
                {
                    value.Invoke();
                }
                catch (Exception ex)
                {
                    await Logger.Log("A timed task failed.", LogSeverity.Critical, ex, "TimedTasks");
                }

                nextTrigger += interval;
                timedTasks[index] = (nextTrigger, interval, value);
            }
        }
        catch (Exception ex)
        {
            await Logger.Log("The timed tasks execution failed catastrophically.", LogSeverity.Critical, ex, "TimedTasks");
        }
    }

    private DiscordClient()
    {
        SocketClient = new(SocketConfig);
        SocketClient.Log += Logger.Log;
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
        if (!ActiveData.GetServer(guildID).ReactionRoleModule.ReactionRoleMessages.TryGetValue(reactionKey, out ReactionRoleMessage message)) return;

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
            await Logger.Log($"Added role of ID: {roleID} to user of id {user.Id}", source: "Reactions");
            await user.AddRoleAsync(guild.GetRole(roleID));
            return;
        }

        await Logger.Log($"Removed role of ID: {roleID} to user of id {user.Id}", source: "Reactions");
        SocketRole role = guild.GetRole(roleID);
        await user.RemoveRoleAsync(role);
    }

    private static async Task ReactionsCleared(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        await Logger.Log($"Reactions cleared", source: "Reactions");
    }

    private static async Task ReactionsRemovedForEmote(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments, IEmote emote)
    {
        await Logger.Log($"Reactions removed for emote", source: "Reactions");
    }
    #endregion

    #region Helpers
    public static SocketGuild GetGuild(ulong serverID) => Client.SocketClient.GetGuild(serverID);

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

    public Task LoginAsync() => SocketClient.LoginAsync(TokenType.Bot, Environment.GetEnvironmentVariable("Token"));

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

        readyFinishedAt = TimeSpan.FromTicks(DateTimeOffset.Now.Ticks);
        Timer.Change(TimeSpan.Zero, new TimeSpan(0, 0, 1));
    }

    private async Task InstanceCommandHandlers()
    {
        Type[] types = Assembly.GetExecutingAssembly().GetTypes();
        Type interfaceType = typeof(ICommandHandler);

        List<(TimeSpan nextTrigger, TimeSpan interval, ExecuteTimedTasksHandler)> timedTasksList = [];

        int typeCount = types.Length;
        for (int i = 0; i < typeCount; i++)
        {
            Type type = types[i];
            MethodInfo[] methods = type.GetMethods();
            foreach (MethodInfo method in methods)
            {
                if (method.GetCustomAttribute<TaskRunner>() is not TaskRunner runner) continue;

                TimeSpan nextTrigger = runner.time + TimeSpan.FromTicks(DateTimeOffset.Now.Ticks);
                timedTasksList.Add((nextTrigger, runner.time, () => method.Invoke(null, [])));
            }

            if (!interfaceType.IsAssignableFrom(type) || type.IsInterface || type.IsAbstract) continue;

            if (Activator.CreateInstance(type) is not ICommandHandler handler) continue;

            SocketClient.SlashCommandExecuted += handler.ExecuteCommand;
            await Logger.Log($"Instanced ICommandHandler with name: {handler.CommandName}", source: "CMDLinker");
        }

        timedTasks = [.. timedTasksList];
    }

    private async Task DownloadMembers()
    {
        foreach (ulong id in ActiveData.LoadedServerIDs)
        {
            await Logger.Log($"Downloading Users for guild: {id}", source: "DCClient");
            SocketGuild guild = SocketClient.GetGuild(id);

            if (guild == null) return;
            await guild.DownloadUsersAsync();
        }
    }

    private async Task GuildMembersDownloaded(SocketGuild arg)
    {
        await Logger.Log($"Downloaded Users", source: "DCClient");

        await foreach (IReadOnlyCollection<IGuildUser>? collection in arg.GetUsersAsync())
        {
            if (collection == null) continue;

            foreach (IGuildUser guildUser in collection)
            {
                ActiveData.GlobalData.UserDatas.UpdateUserLastSeen(guildUser.Id);
            }
        }

        await ActiveData.SaveGlobalData();
    }
    #endregion
}
