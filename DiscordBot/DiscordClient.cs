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

    private DiscordClient()
    {
        SocketClient = new(SocketConfig);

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
