using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.Services;
public class DiscordEventsService : IDiscordReactionsService, IServiceInitializable
{
    private DiscordSocketClient SocketClient { get; }
    private DiscordDbContext DbContext { get; }
    private IDiscordClientLogger Logger { get; }
    private IGlobalUserService UserService { get; }
    private IReactionRoleService ReactionRoleService { get; }
    private IBirthdayService BirthdayService { get; }
    private IDBDiscordGuildService GuildService { get; }

    public DiscordEventsService(DiscordDbContext dbContext, DiscordSocketClient client, IDiscordClientLogger logger, IGlobalUserService userService, IReactionRoleService reactionRoleService, IBirthdayService birthdayService, IDBDiscordGuildService guildService)
    {
        SocketClient = client;
        DbContext = dbContext;

        Logger = logger;
        UserService = userService;
        ReactionRoleService = reactionRoleService;
        BirthdayService = birthdayService;
        GuildService = guildService;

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
            await Logger.Log($"Added role of ID: {roleId} to user of id {user.Id}", source: "ReactRole");
            await user.AddRoleAsync(guild.GetRole(roleId));
            return;
        }

        await Logger.Log($"Removed role of ID: {roleId} to user of id {user.Id}", source: "ReactRole");
        SocketRole role = guild.GetRole(roleId);
        await user.RemoveRoleAsync(role);
    }

    private async Task ReactionsCleared(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        await Logger.Log($"Reactions cleared", source: "ReactRole");
    }

    private async Task ReactionsRemovedForEmote(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments, IEmote emote)
    {
        await Logger.Log($"Reactions removed for emote", source: "ReactRole");
    }
    #endregion

    private async Task GuildMembersDownloaded(SocketGuild guild)
    {
        await Logger.Log($"Downloaded Users for guild: {guild.Id}", source: "DCClient");

        if (!GuildService.GuildIsInitialized(guild.Id)) return;

        List<Task> userTasks = [];
        await foreach (IReadOnlyCollection<IGuildUser>? collection in guild.GetUsersAsync())
        {
            if (collection == null) continue;

            foreach (IGuildUser user in collection)
            {
                userTasks.Add(UserService.GetOrCreateUser(user.Id).ContinueWith(async task =>
                {
                    DiscordUser discordUser = await task;
                    discordUser.LastSeen = DateTime.Now;

                    await BirthdayService.SetUserMissingState(guild.Id, user.Id, false, false);
                }));
            }
        }

        Task waitingTask = Task.WhenAll(userTasks).ContinueWith(async task =>
        {
            await task;
            await DbContext.SaveChangesAsync().ConfigureAwait(false);
            await Logger.Log($"Updated last seen status for users of guild: {guild.Id}", source: "DCClient");
        });

        waitingTask.RunAsync(ex => Logger.LogError(ex, $"An error occured trying to register downloaded users for guild with id: {guild.Id}.", "Startup"));
    }
}
