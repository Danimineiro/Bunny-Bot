using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

internal class ClearReactionRoleMessage(DiscordSocketClient client, IDiscordClientLogger logger, IReactionEmoteService emotes, IReactionRoleService roles) : IInjectableCommand<ClearReactionRoleMessage, ClearReactionRoleMessage.Parms>
{
    private const string LogNameShort = "ReactRoleClear";
    public static string CommandName => "reaction_roles clear";

    async Task IInjectableCommand<ClearReactionRoleMessage, Parms>.Run(SocketSlashCommand command, Parms parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();
        (ulong messageId, IChannel channel) = parms;

        SocketGuild guild = client.GetGuild(guildId);
        GuildPermissions guildPermissions = guild.GetUser(client.CurrentUser.Id).GuildPermissions;
        ReactionRolesHelper.ErrorIfReactionRolePermissionsUnavailable(guildPermissions);
        await logger.Log($"A user is trying to clear a reactionRoleMessage on a message with Id: {messageId}", source: LogNameShort);

        await roles.RemoveReactionRoleMessage(guildId, channel.Id, messageId);
        await logger.Log($"Cleared a reactionRoleMessage on a message with Id: {messageId}", source: LogNameShort);

        string content = $"Changes to reactions will no longer be tracked on the specified message. {emotes.RandomEmote(guildId, EmoteType.Happy)}";
        if (!guild.CurrentUser.GetPermissions(guild.GetChannel(channel.Id)).Has(ChannelPermission.ManageMessages))
        {
            content += $"\nPlease remove reactions manually as the bot does not have the permission to manage messages in {channel.Mention}.";
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = content);
    }

    Parms IInjectableCommand<ClearReactionRoleMessage, Parms>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["message_id"] is not string message_id || !ulong.TryParse(message_id, out ulong messageId)) throw new CommandHandlerException("The given message_id could not be parsed.");
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The given channel could not be parsed.");

        return new Parms
        {
            MessageId = messageId,
            Channel = channel
        };
    }

    private record Parms
    {
        public required ulong MessageId { get; init; }
        public required IGuildChannel Channel { get; init; }

        public void Deconstruct(out ulong messageId, out IChannel channel) =>
            (messageId, channel) = (MessageId, Channel);
    }
}
