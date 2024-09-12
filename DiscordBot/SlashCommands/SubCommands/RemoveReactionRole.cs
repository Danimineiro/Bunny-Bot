using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.SlashCommands.SubCommands;

internal class RemoveReactionRole : ISubCommandHandler
{
    public string SubCommandName { get; } = "remove";

    public string LogNameShort { get; } = "ReactRoleRm";

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["message_id"] is not string message_id) throw new CommandHandlerException("The given message_id could not be parsed.");
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The given channel could not be parsed.");

        bool filterEmoji = parms["reaction_emote"] is not string reaction_emoji;
        bool filterRole = parms["reaction_role"] is not string reaction_role;

        if (!(filterEmoji || filterRole)) throw new CommandHandlerException("You have to either specify reaction_emote, reaction_role or use the clear subcommand to clear all reactions.");


    }
}
