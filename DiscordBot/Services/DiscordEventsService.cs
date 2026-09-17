using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Guild;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using System.ComponentModel;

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
    private IMessageLoggingService MessageLoggingService { get; }
    private SemaphoreSlim Semaphore { get; } = new(1, 1);

    public DiscordEventsService(DiscordDbContext dbContext, DiscordSocketClient client, IDiscordClientLogger logger, IGlobalUserService userService, IReactionRoleService reactionRoleService, IBirthdayService birthdayService, IDBDiscordGuildService guildService, IMessageLoggingService messageLoggingService)
    {
        SocketClient = client;
        DbContext = dbContext;

        Logger = logger;
        UserService = userService;
        ReactionRoleService = reactionRoleService;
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

        SocketClient.UserLeft += UserLeft;
        SocketClient.UserBanned += UserBanned;

        SocketClient.Connected += Connected;

        SocketClient.SelectMenuExecuted += SendSelectMenuTimeoutMessage;
    }

    private async Task SendSelectMenuTimeoutMessage(SocketMessageComponent component)
    {
        if (component.CreatedAt.LocalDateTime.AddMinutes(15) > DateTimeOffset.Now) return;

        await component.RespondAsync("That interaction was too old. Please restart.", ephemeral: true);
        return;
    }

    private async Task Connected()
    {
        try
        {
            await SocketClient.SetCustomStatusAsync("Munching on carrots..");
        }
        catch(Exception ex)
        {
            await Logger.LogError(ex, ex.Message, "StatusSetter");
        }
    }

    #region Message Logging
    private async Task MessageEdited(Cacheable<IMessage, ulong> messageArguments, SocketMessage message, ISocketMessageChannel channel)
    {
        if (!await DiscordDbContext.DbContextSemaphore.WaitAsync(10000)) 
        {
            await Logger.LogWarning("Couldn't acquire lock to log a message edited event", "Events");
            return; 
        }
        try
        {
            await MessageLoggingService.MessageEdited(messageArguments, message, channel);
        }
        finally
        {
            DiscordDbContext.DbContextSemaphore.Release();
        }
    }

    private async Task MessageDeleted(Cacheable<IMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        if (!await DiscordDbContext.DbContextSemaphore.WaitAsync(10000))
        {
            await Logger.LogWarning("Couldn't acquire lock to log a message ddited event", "Events");
            return;
        }
        try
        {
            await MessageLoggingService.MessageDeleted(messageArguments, channelArguments);
        }
        finally
        {
            DiscordDbContext.DbContextSemaphore.Release();
        }
    }
    private async Task ThreadDeleted(Cacheable<SocketThreadChannel, ulong> deletedThreadCache)
    {
        if (!await DiscordDbContext.DbContextSemaphore.WaitAsync(10000))
        {
            await Logger.LogWarning("Couldn't acquire lock to log a thread deleted event", "Events");
            return;
        }
        try
        {
            await MessageLoggingService.ThreadDeleted(deletedThreadCache);
        }
        finally
        {
            DiscordDbContext.DbContextSemaphore.Release();
        }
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

    private async Task UserKicked(SocketUser user, SocketGuild guild)
    {
        await MessageLoggingService.UserKicked(guild, user);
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

        if (!await DiscordDbContext.DbContextSemaphore.WaitAsync(10000))
        {
            await Logger.LogWarning("Couldn't acquire lock to work through a reaction added or removed event.", "Events");
            return;
        }

        try
        {
            ulong roleId;
            try
            {
                if (!ReactionRoleService.ReactionRolePresentForGuild(guildId, channelId, messageId, emoteString, out roleId)) return;
            }
            catch (Exception ex)
            {
                string errorMessage = $"Something went wrong when trying to add or remove a role from you in {guild.Name}.\nPlease try to use the reaction button again.";
                await Logger.LogError(ex, errorMessage, "Roles");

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
        finally
        {
            DiscordDbContext.DbContextSemaphore.Release();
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
