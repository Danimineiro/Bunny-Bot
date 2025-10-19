using DataLayer;
using DataLayer.Components;
using Discord;
using Discord.Net;
using Discord.WebSocket;

namespace DiscordBot.Services;
public class DiscordEventsService : IDiscordReactionsService, IServiceInitializable
{
    private DiscordSocketClient SocketClient { get; }
    private DiscordDbContext DbContext { get; }
    private IDiscordClientLogger Logger { get; }
    private IGlobalUserService UserService { get; }
    private IReactionRoleService ReactionRoleService { get; }
    private IRoleDependencyService RoleDependencyService { get; }
    private IBirthdayService BirthdayService { get; }
    private IDBDiscordGuildService GuildService { get; }
    private IMessageLoggingService MessageLoggingService { get; }
    private SemaphoreSlim Semaphore { get; } = new(1, 1);

    public DiscordEventsService(DiscordDbContext dbContext, DiscordSocketClient client, IDiscordClientLogger logger, IGlobalUserService userService, IReactionRoleService reactionRoleService, IRoleDependencyService roleDependencyService, IBirthdayService birthdayService, IDBDiscordGuildService guildService, IMessageLoggingService messageLoggingService)
    {
        SocketClient = client;
        DbContext = dbContext;

        Logger = logger;
        UserService = userService;
        ReactionRoleService = reactionRoleService;
        RoleDependencyService = roleDependencyService;
        BirthdayService = birthdayService;
        GuildService = guildService;
        MessageLoggingService = messageLoggingService;

        SocketClient.ReactionAdded += ReactionAdded;
        SocketClient.ReactionRemoved += ReactionRemoved;
        SocketClient.ReactionsCleared += ReactionsCleared;
        SocketClient.ReactionsRemovedForEmote += ReactionsRemovedForEmote;
        SocketClient.GuildMembersDownloaded += GuildMembersDownloaded;

        SocketClient.MessageDeleted += MessageDeleted;
        SocketClient.MessageUpdated += MessageEdited;

        SocketClient.ThreadDeleted += ThreadDeleted;

        SocketClient.GuildMemberUpdated += GuildMemberUpdated;
        SocketClient.UserLeft += UserLeft;
        SocketClient.UserBanned += UserBanned;

        SocketClient.Connected += Connected;

    }

    private async Task Connected()
    {
        await SocketClient.SetCustomStatusAsync("Munching on carrots..");
    }

    private async Task GuildMemberUpdated(Cacheable<SocketGuildUser, ulong> arg1, SocketGuildUser guildUser)
    {
        if (guildUser.IsBot) return;
        if (guildUser.GuildPermissions.BanMembers) return;

        SocketRole[] roles = await RoleDependencyService.GetRolesToRemove(guildUser);

        await guildUser.RemoveRolesAsync(roles);

        if (roles.Length != 0)
        {
            await Logger.LogInformation($"Roles were removed from user with Id: {guildUser.Id}, because they were missing dependencies. Ids of roles removed: {string.Join(", ", roles.Select(role => role.Id))}.", "RM_Role");
        }
    }

    #region Message Logging
    private async Task MessageEdited(Cacheable<IMessage, ulong> messageArguments, SocketMessage message, ISocketMessageChannel channel)
    {
        await MessageLoggingService.MessageEdited(messageArguments, message, channel);
    }

    private async Task MessageDeleted(Cacheable<IMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        await MessageLoggingService.MessageDeleted(messageArguments, channelArguments);
    }
    private async Task ThreadDeleted(Cacheable<SocketThreadChannel, ulong> deletedThreadCache)
    {
        await MessageLoggingService.ThreadDeleted(deletedThreadCache);
    }

    #endregion

    #region User logging
    private async Task UserLeft(SocketGuild guild, SocketUser user)
    {
        await MessageLoggingService.UserLeft(guild, user);
    }

    private async Task UserBanned(SocketUser user, SocketGuild guild)
    {
        await MessageLoggingService.UserBanned(guild, user);
    }
    #endregion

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

        SocketGuild guild = SocketClient.GetGuild(guildId);
        SocketGuildUser user = guild.GetUser(socketArguments.UserId);

        ulong roleId;
        try
        {
            if (!ReactionRoleService.ReactionRolePresentForGuild(guildId, channelId, messageId, emoteString, out roleId)) return;
        }
        catch
        {
            string errorMessage = $"Something went wrong when trying to add or remove a roll from you in {guild.Name}.\nPlease try to use the reaction button again.";

            IDMChannel channel = await user.CreateDMChannelAsync();
            await channel.SendMessageAsync(errorMessage);
            return;
        }

        if (user.IsBot) return;

        try
        {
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
        catch (HttpException ex)
        {
            string? errorMessage = ex.DiscordCode switch
            {
                DiscordErrorCode.InsufficientPermissions => 
                    "The bot couldn't add the role you want because it lacked permissions to do so." +
                    "\n(The role it was trying to add it listed higher in the roles editing screen than the roles the bot itself has.)",

                DiscordErrorCode.MissingPermissions => "The bot couldn't add the role you want because it does not have permissions to manage roles.",
                _ => "The bot couldn't add the role you want because of an unknown reason."
            };

            errorMessage += $"\nPlease contact the server moderators of {guild.Name}, where you tried to use reaction roles in, about this error.";

            IDMChannel channel = await user.CreateDMChannelAsync();
            await channel.SendMessageAsync(errorMessage);
        }
        catch 
        {
            throw;
        }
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
        await Semaphore.WaitAsync();

        try
        {
            await Logger.Log($"Downloaded Users for guild: {guild.Id}", source: "DCClient");

            if (!GuildService.GuildIsInitialized(guild.Id)) return;

            await Logger.Log($"Processing {guild.Users.Count} users for guild {guild.Id}...");
            HashSet<ulong> userIds = [.. guild.Users.Select(user => user.Id)];
            await BirthdayService.SetUsersSeen(guild.Id, userIds);

            await DbContext.SaveChangesAsync();
            await Logger.Log($"Updated last seen status for users of guild: {guild.Id}", source: "DCClient");
        }
        catch (Exception ex)
        {
            await Logger.LogError(ex, $"An error occured marking users as seen for guild with id: {guild.Id}.", "Startup");
        }
        finally
        {
            Semaphore.Release();
        }
    }
}
