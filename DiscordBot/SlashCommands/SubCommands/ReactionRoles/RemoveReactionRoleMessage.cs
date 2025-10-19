using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal class RemoveReactionRoleMessage : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IReactionRoleService ReactionRoleService { get; } = Program.Services.GetRequiredService<IReactionRoleService>();
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public string CommandName { get; } = "remove";
    public string LogNameShort { get; } = "ReactRoleRm";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerAndTryRemovePresence;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.ReactionModule;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["message_id"] is not string message_id || !ulong.TryParse(message_id, out ulong messageId)) throw new CommandHandlerException("The given message_id could not be parsed.");
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The given channel could not be parsed.");

        bool filterByEmoji = parms.TryGetValue("reaction_emote", out object? reactionEmojObj);
        bool filterByRole = parms.TryGetValue("reaction_role", out object? reactionRoleObj);

        if (!(filterByEmoji || filterByRole)) throw new CommandHandlerException("You have to either specify reaction_emote, reaction_role or use the clear subcommand to clear all reactions.");
        if (command.GuildId is not ulong guildId) throw new CommandHandlerException("We couldn't detect the id of the Server that you are in.");

        SocketGuild guild = DiscordClient.GetGuild(guildId);
        GuildPermissions guildPermissions = guild.GetUser(DiscordClient.CurrentUser.Id).GuildPermissions;
        ReactionRolesRouter.ErrorIfReactionRolePermissionsUnavailable(guildPermissions);

        await DiscordClientLogger.Log($"A user is trying to remove a reaction role button on message with an id of {messageId}", source: LogNameShort);

        string emoji = string.Empty;

        bool removedEntry = false;
        string parameterText = string.Empty;

        if (filterByEmoji)
        {
            if (reactionEmojObj is not string emoteString) throw new CommandHandlerException($"A emote {reactionEmojObj} was provided, but couldn't be parsed.");

            await ReactionRoleService.RemoveReactionRoleMessageEmote(guildId, channel.Id, messageId, emoteString);

            removedEntry = true;
            parameterText = $"{{Emoji: {emoteString}}}";
        }
        else if (filterByRole)
        {
            if (reactionRoleObj is not SocketRole role) throw new CommandHandlerException("A role was provided, but couldn't be parsed.");

            await ReactionRoleService.RemoveReactionRoleMessageEmote(guildId, channel.Id, messageId, role.Id);

            removedEntry = true;
            parameterText = $"{{RoleID: {role.Mention}}}";
        }

        if (!removedEntry)
        {
            await DiscordClientLogger.Log($"A user didn't succeed in removing a reactionRoleMessage emote on a message with Id: {messageId} given parameter: {parameterText}", source: LogNameShort);
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Could not find a reaction role message to remove with your given parameter: {parameterText}");
            return;
        }

        string content = $"Successfully removed the reaction role reaction with the specified parameters. {ReactionEmoteService.RandomEmote(guildId, EmoteType.Hype)}";
        if (!guild.CurrentUser.GetPermissions(guild.GetChannel(channel.Id)).Has(ChannelPermission.ManageMessages))
        {
            content += $"\nPlease remove reaction from the message manually as the bot does not have the permission to manage messages in {channel.GetChannelMention()}.";
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = content);
    }
}
