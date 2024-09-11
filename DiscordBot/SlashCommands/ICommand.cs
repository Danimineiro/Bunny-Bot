using Discord.WebSocket;

namespace DiscordBot.SlashCommands;

internal interface ICommand
{
    string CommandName { get; }
    string LogNameShort { get; }

    Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms);
}
