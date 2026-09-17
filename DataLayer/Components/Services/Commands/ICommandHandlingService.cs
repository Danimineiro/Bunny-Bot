using Discord.WebSocket;

namespace DataLayer.Components.Services.Commands;

public interface ICommandHandlingService
{
    public Task HandleCommandError(SocketSlashCommand command, string commandName, Exception exception);
}
