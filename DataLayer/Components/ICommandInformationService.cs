using Discord.WebSocket;

namespace DataLayer.Components;

public interface ICommandInformationService
{
    public Task<SocketApplicationCommand> GetCommandWithName(string commandName);
}
