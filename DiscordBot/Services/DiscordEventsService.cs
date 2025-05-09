using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.ServiceModules;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;
using Discord.WebSocket;
using System.Numerics;

namespace DiscordBot.Services;
public class DiscordEventsService : IDiscordReactionsService, IServiceInitializable
{
    private DiscordSocketClient SocketClient { get; }
    private IDiscordClientLogger DiscordClientLogger { get; }
    private IGlobalUserService UserService { get; }
    private IGuildDataService ServerDataService { get; }

    public DiscordEventsService(DiscordSocketClient client, IDiscordClientLogger logger, IGlobalUserService userService, IGuildDataService serverDataService)
    {
        SocketClient = client;
        DiscordClientLogger = logger;
        UserService = userService;
        ServerDataService = serverDataService;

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
        if (await channelArguments.GetOrDownloadAsync() is not ITextChannel { Id: ulong channelID, Guild.Id: ulong guildID }) return;

        BigInteger reactionKey = ReactionRoleModule.GetBigInt(channelID, messageID);
        if (!ServerDataService.GetGuildData(guildID).ReactionRoleModule.ReactionRoleMessages.TryGetValue(reactionKey, out ReactionRoleMessage message)) return;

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

    private async Task ReactionsCleared(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments)
    {
        await DiscordClientLogger.Log($"Reactions cleared", source: "Reactions");
    }

    private async Task ReactionsRemovedForEmote(Cacheable<IUserMessage, ulong> messageArguments, Cacheable<IMessageChannel, ulong> channelArguments, IEmote emote)
    {
        await DiscordClientLogger.Log($"Reactions removed for emote", source: "Reactions");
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
