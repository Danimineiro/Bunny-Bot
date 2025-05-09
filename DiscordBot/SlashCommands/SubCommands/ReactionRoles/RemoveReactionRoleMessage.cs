using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.Emotes;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.Numerics;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal class RemoveReactionRoleMessage : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();

    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>(); 

    public string CommandName { get; } = "remove";
    public string LogNameShort { get; } = "ReactRoleRm";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerAndTryRemovePresence;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.ReactionModule;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["message_id"] is not string message_id || !ulong.TryParse(message_id, out ulong messageID)) throw new CommandHandlerException("The given message_id could not be parsed.");
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The given channel could not be parsed.");

        bool filterEmoji = parms.TryGetValue("reaction_emote", out object? reactionEmojObj);
        bool filterRole = parms.TryGetValue("reaction_role", out object? reactionRoleObj);

        if (!(filterEmoji || filterRole)) throw new CommandHandlerException("You have to either specify reaction_emote, reaction_role or use the clear subcommand to clear all reactions.");
        if (command.GuildId is not ulong guildId) throw new CommandHandlerException("We couldn't detect the id of the Server that you are in.");

        BigInteger messageChannelID = ReactionRoleModule.GetBigInt(channel.Id, messageID);
        await DiscordClientLogger.Log($"A user is trying to remove a reactionRoleMessage with an id of {messageChannelID}", source: LogNameShort);

        GuildData guildData = ServerDataService.GetGuildData(guildId);
        ReactionRoleModule reactionRoleModule = guildData.ReactionRoleModule;
        if (!reactionRoleModule.ReactionRoleMessages.TryGetValue(messageChannelID, out ReactionRoleMessage message)) throw new CommandHandlerException("Could not find a reaction role message to act on with the given Channel and MessageID");

        bool removedEntry = false;
        string emoji = string.Empty;
        List<string> parameters = [];
        if (filterEmoji && reactionEmojObj is string reaction_emoji)
        {
            emoji = reaction_emoji;
            parameters.Add($"Emoji: {reaction_emoji}");
            removedEntry = message.EmojiRoleDic.TryRemove(reaction_emoji, out _);
        }

        if (!removedEntry && filterRole && reactionRoleObj is SocketRole reaction_role)
        {
            parameters.Add($"RoleID: {reaction_role.Id}");
            string? foundKey = null;

            foreach ((string key, ulong roleID) in message.EmojiRoleDic)
            {
                if (roleID != reaction_role.Id) continue;
                foundKey = key;

                break;
            }

            if (foundKey != null)
            {
                emoji = foundKey;
                removedEntry = message.EmojiRoleDic.TryRemove(foundKey, out _);
            }
        }

        if (!removedEntry)
        {
            string stringParms = string.Join(", and ", parameters);
            await DiscordClientLogger.Log($"A user didn't succeed in removing a reactionRoleMessage with a key of {messageChannelID} with parameters: {stringParms}", source: LogNameShort);
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Could not find a reaction role message to remove with your given parameters: {stringParms}");
            return;
        }

        if (message.EmojiRoleDic.IsEmpty) reactionRoleModule.ReactionRoleMessages.Remove(messageChannelID, out ReactionRoleMessage _);

        await message.RemoveReaction(DiscordClient.GetGuild(guildId), emoji, DiscordClientLogger);

        await DiscordClientLogger.Log($"A user succeeded in removing a reactionRoleMessage with a key of {messageChannelID}", source: LogNameShort);
        await command.ModifyOriginalResponseAsync(message => message.Content = $"Successfully removed the reaction role reaction with the specified parameters. {ReactionEmoteService.RandomEmote(guildId, EmoteType.Hype)}");
    }
}
