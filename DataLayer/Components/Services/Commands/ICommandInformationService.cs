using Discord.WebSocket;

namespace DataLayer.Components.Services.Commands;

public interface ICommandInformationService
{
    public Task<SocketApplicationCommand> GetCommandWithName(string commandName);
    public Task<IReadOnlyCollection<SocketApplicationCommand>> GetCommands();
    public void Clear();
}
