using Discord.WebSocket;

namespace DataLayer.Components;

public interface ICommandInformationService
{
    public Task<SocketApplicationCommand> GetCommandWithName(string commandName);
    public Task<IReadOnlyCollection<SocketApplicationCommand>> GetCommands();
    public void Clear();
}
