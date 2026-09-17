using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal class RemoveReactionRoleMessage(DiscordSocketClient client, IDiscordClientLogger logger, IReactionEmoteService emotes, IReactionRoleService reactions) : IInjectableCommand<RemoveReactionRoleMessage>
{
    private const string LogNameShort = "ReactRoleRm";
    public static string CommandName => "reaction_roles remove";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["message_id"] is not string message_id || !ulong.TryParse(message_id, out ulong messageId)) throw new CommandHandlerException("The given message_id could not be parsed.");
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The given channel could not be parsed.");

        bool filterByEmoji = parms.TryGetValue("reaction_emote", out object? reactionEmojObj);
        bool filterByRole = parms.TryGetValue("reaction_role", out object? reactionRoleObj);

        if (!(filterByEmoji || filterByRole)) throw new UserErrorException("You have to either specify reaction_emote, reaction_role or use the clear subcommand to clear all reactions.");
        if (command.GuildId is not ulong guildId) throw new CommandHandlerException("We couldn't detect the id of the Server that you are in.");

        SocketGuild guild = client.GetGuild(guildId);
        GuildPermissions guildPermissions = guild.GetUser(client.CurrentUser.Id).GuildPermissions;
        ReactionRolesHelper.ErrorIfReactionRolePermissionsUnavailable(guildPermissions);

        await logger.Log($"A user is trying to remove a reaction role button on message with an id of {messageId}", source: LogNameShort);

        string emoji = string.Empty;

        bool removedEntry = false;
        string parameterText = string.Empty;

        if (channel is not ISocketMessageChannel messageChannel) throw new CommandHandlerException("The message provided couldn't be found because it is not in a SocketMessageChannel.");
        if (await messageChannel.GetMessageAsync(messageId) is null) throw new UserErrorException("The message can not be found.", "Please check that the bot has the required permissions to view the message, and that the message still exists.");

        if (filterByEmoji)
        {
            if (reactionEmojObj is not string emoteString) throw new CommandHandlerException($"A emote {reactionEmojObj} was provided, but couldn't be parsed.");

            await reactions.RemoveReactionRoleMessageEmote(guildId, channel.Id, messageId, emoteString);

            removedEntry = true;
            parameterText = $"{{Emoji: {emoteString}}}";
        }
        else if (filterByRole)
        {
            if (reactionRoleObj is not SocketRole role) throw new CommandHandlerException("A role was provided, but couldn't be parsed.");

            await reactions.RemoveReactionRoleMessageEmote(guildId, channel.Id, messageId, role.Id);

            removedEntry = true;
            parameterText = $"{{RoleID: {role.Mention}}}";
        }

        if (!removedEntry)
        {
            await logger.Log($"A user didn't succeed in removing a reactionRoleMessage emote on a message with Id: {messageId} given parameter: {parameterText}", source: LogNameShort);
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Could not find a reaction role message to remove with your given parameter: {parameterText}");
            return;
        }

        string content = $"Successfully removed the reaction role reaction with the specified parameters. {emotes.RandomEmote(guildId, EmoteType.Hype)}";
        if (!guild.CurrentUser.GetPermissions(guild.GetChannel(channel.Id)).Has(ChannelPermission.ManageMessages))
        {
            content += $"\nPlease remove reaction from the message manually as the bot does not have the permission to manage messages in {channel.Mention}.";
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = content);
    }
}
