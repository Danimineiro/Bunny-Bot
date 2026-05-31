using Discord.WebSocket;

namespace DataLayer.Components;

public interface ICommandInformationService
{
    public IReadOnlyCollection<SocketApplicationCommand> Commands { get; }

    public Task<SocketApplicationCommand> GetCommandWithName(string commandName);
    public void Clear();
}
