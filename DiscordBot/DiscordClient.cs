using DataLayer.Components;
using DataLayer.Components.Json;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using DiscordBot.CommandHandlers;
using DiscordBot.Properties;
using System.Diagnostics;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Threading.Channels;

namespace DiscordBot;

public sealed class DiscordClient : IDisposable, IAsyncDisposable
{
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

        if (socketArguments.Emote is not Emote emoji) return;
        if (!message.EmojiRoleDic.TryGetValue(emoji.ToString(), out ulong roleID)) return;

        SocketGuild guild = SocketClient.GetGuild(guildID);
        SocketGuildUser user = guild.GetUser(socketArguments.UserId);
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

    private async Task OnSocketClientReady()
    {
        Task[] onreadyTasks =
        {
            CMDBuilder(),
            DownloadMembers()
        };

        await Task.WhenAll(onreadyTasks);

        foreach (SocketGuild? item in SocketClient.Guilds)
        {
            if (item != null)
            {
                foreach (SocketTextChannel? item1 in item.TextChannels)
                {
                    if (item1 != null)
                    {
                        Debug.WriteLine("Here");
                    }
                }
            }
        }
    }

    public static SocketGuild GetGuild(ulong serverID) => Client.SocketClient.GetGuild(serverID);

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

    public async Task CMDBuilder()
    {
        Assembly running = Assembly.GetExecutingAssembly();

        Type[] types = running.GetTypes();
        int typeCount = types.Length;

        for (int i = 0; i < typeCount; i++)
        {
            Type type = types[i];
            Type interfaceType = typeof(ICommandHandler);
            if (!interfaceType.IsAssignableFrom(type) || type.IsInterface) continue;

            if (Activator.CreateInstance(type) is not ICommandHandler handler) continue;

            SocketClient.SlashCommandExecuted += handler.ExecuteCommand;
            await Logger.Log($"Deserialized Command with name: {handler.CommandName}", LogSeverity.Info, source: "CMDBuilder");
        }

        await foreach (SlashCommandBuilder? builder in CommandBuilder.SlashCommandBuilders(Resources.ResourceNames, running))
        {
            if (builder == null) return;
            try
            {
                await SocketClient.CreateGlobalApplicationCommandAsync(builder.Build());
                await Logger.Log($"Build command with name: {builder.Name}", LogSeverity.Info, source: "CMDBuilder");
            }
            catch (HttpException ex)
            {

                await Logger.Log($"Error building command: {builder.Name}:\n{JsonSerializer.Serialize(ex.Errors)}", LogSeverity.Critical, source: "CMDBuilder");
            }
        }
    }
}
