using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Model.Guilds.RoleManagement.ReactionRoles;
using DataLayer.Utils;
using Discord;
using Discord.Net;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

public class AddReactionRoleMessage(DiscordSocketClient client, IDiscordClientLogger logger, IReactionEmoteService emotes, IReactionRoleService reactions) : IInjectableCommand<AddReactionRoleMessage, AddReactionRoleMessage.Parms>
{
    private const string LogNameShort = "ReactRoleAdd";
    public static string CommandName => "reaction_roles add";

    async Task IInjectableCommand<AddReactionRoleMessage, Parms>.Run(SocketSlashCommand command, Parms parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();
        SocketGuild guild = client.GetGuild(guildId);

        (SocketRole role, string emoteString, string message_link) = parms;

        (ulong channelId, ulong messageId) = await guild.VerifyMessageLink(message_link);
        VerificationHelper.VerifyAndParseReaction(ref emoteString);

        GuildPermissions guildPermissions = guild.GetUser(client.CurrentUser.Id).GuildPermissions;
        ReactionRolesHelper.ErrorIfReactionRolePermissionsUnavailable(guildPermissions);

        if (guild.GetRole(role.Id) == null) throw new UserErrorException($"Please check that the given role is assignable. The role was {role.Name}");

        try
        {
            await reactions.AddReactionRoleToMessage(guildId, channelId, messageId, role.Id, emoteString);
        }
        catch (NullReferenceException ex) when (ex?.TargetSite?.Name.Equals(nameof(GuildReactionRoleMessageEmote.CreateReaction), StringComparison.Ordinal) ?? false)
        {
            throw new UserErrorException("The message can not be found.", "Please check that the bot has the required permissions to view the message, and that the message still exists.");
        }
        catch (HttpException ex)
        {
            if (ex.DiscordCode == DiscordErrorCode.UnknownEmoji) throw new UserErrorException("One or more of the provided emoji couldn't be found.", "Please check that the emoji you provided are emoji from your server.");
            return;
        }

        await logger.Log($"Successfully added a new reactionRoleMessage to the server with ID: {guildId}", source: LogNameShort);
        await command.ModifyOriginalResponseAsync(message => message.Content = $"{emotes.RandomEmote(guildId, EmoteType.Happy)} Successfully added a new reaction role to your [message]({message_link})!");
    }

    Parms IInjectableCommand<AddReactionRoleMessage, Parms>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["reaction_role"] is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");
        if (parms["reaction_emoji"] is not string emoteString) throw new CommandHandlerException("The given reaction could not be parsed.");
        if (parms["message_link"] is not string message_link) throw new CommandHandlerException("The given message link could not be parsed.");

        return new Parms
        {
            Role = role,
            EmoteString = emoteString,
            MessageLink = message_link
        };
    }

    private record Parms
    {
        public required SocketRole Role { get; init; }
        public required string EmoteString { get; init; }
        public required string MessageLink { get; init; }

        public void Deconstruct(out SocketRole role, out string emoteString, out string message_link) =>
            (role, emoteString, message_link) = (Role, EmoteString, MessageLink);
    }
}
