using DataLayer.Model.GlobalData.GlobalUsers;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands;

internal interface ICommand
{
    string CommandName { get; }
    string LogNameShort { get; }
    PostCommandAction PostCommandAction { get; }
    ServicePresence AssociatedPresence { get; }
    Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms);
}
