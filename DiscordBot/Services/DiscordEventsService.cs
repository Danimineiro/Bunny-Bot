using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.ServiceModules;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.Services;
public class DiscordEventsService : IDiscordReactionsService, IServiceInitializable
{
    private DiscordSocketClient SocketClient { get; }
    private IDiscordClientLogger DiscordClientLogger { get; }
    private IGlobalUserService UserService { get; }
    private IGuildDataService ServerDataService { get; }
    private IReactionRoleService ReactionRoleService { get; }

    public DiscordEventsService(DiscordSocketClient client, IDiscordClientLogger logger, IGlobalUserService userService, IGuildDataService serverDataService, IReactionRoleService reactionRoleService)
    {
        SocketClient = client;
        DiscordClientLogger = logger;
        UserService = userService;
        ServerDataService = serverDataService;
        ReactionRoleService = reactionRoleService;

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
        if (await messageArguments.GetOrDownloadAsync() is not { Id: ulong messageId }) return;
        if (await channelArguments.GetOrDownloadAsync() is not ITextChannel { Id: ulong channelId, Guild.Id: ulong guildId }) return;

        string emoteString = socketArguments.Emote switch
        {
            Emote emote => emote.ToString(),
            Emoji emoji => emoji.Name,
            _ => string.Empty
        };

        if (!ReactionRoleService.ReactionRolePresentForGuild(guildId, channelId, messageId, emoteString, out ulong roleId)) return;

        SocketGuild guild = SocketClient.GetGuild(guildId);
        SocketGuildUser user = guild.GetUser(socketArguments.UserId);

        if (user.IsBot) return;
        if (addRole)
        {
            await DiscordClientLogger.Log($"Added role of ID: {roleId} to user of id {user.Id}", source: "ReactRole");
            await user.AddRoleAsync(guild.GetRole(roleId));
            return;
        }

        await DiscordClientLogger.Log($"Removed role of ID: {roleId} to user of id {user.Id}", source: "ReactRole");
        SocketRole role = guild.GetRole(roleId);
        await user.RemoveRoleAsync(role);
    }

    private async Task ReactionsCleared(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        await DiscordClientLogger.Log($"Reactions cleared", source: "ReactRole");
    }

    private async Task ReactionsRemovedForEmote(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments, IEmote emote)
    {
        await DiscordClientLogger.Log($"Reactions removed for emote", source: "ReactRole");
    }
    #endregion

    private async Task GuildMembersDownloaded(SocketGuild arg)
    {
        await DiscordClientLogger.Log($"Downloaded Users", source: "DCClient");

        if (!ServerDataService.TryGetGuildData(arg.Id, out GuildData? data)) return;

        await foreach (IReadOnlyCollection<IGuildUser>? collection in arg.GetUsersAsync().ConfigureAwait(false))
        {
            if (collection == null) continue;

            foreach (IGuildUser guildUser in collection)
            {
                await UserService.UpdateUserLastSeen(guildUser.Id);
                if (data.BirthdayModule.MissingUsers.TryRemove(guildUser.Id, out _))
                {
                    await DiscordClientLogger.Log("Removed missing user mark from birthdaymodule", source: "DCClient");
                }
            }
        }

        if (UserService is ISaveableModule module) await module.SaveModule();
    }
}
