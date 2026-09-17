using Discord.WebSocket;

namespace DataLayer.Components.Services.Commands;

public class CommandInformationService(DiscordSocketClient socketClient, IDiscordClientLogger logger) : ICommandInformationService
{
    private const string LOGGING_SOURCE = "CMD_INFO";

    private DiscordSocketClient SocketClient { get; } = socketClient;
    private IDiscordClientLogger Logger { get; } = logger;

    private IReadOnlyCollection<SocketApplicationCommand> Commands { get; set; } = [];

    public async Task<IReadOnlyCollection<SocketApplicationCommand>> GetCommands()
    {
        await RefreshCommandsIfEmpty();
        return Commands;
    }

    public async Task<SocketApplicationCommand> GetCommandWithName(string commandName)
    {
        await RefreshCommandsIfEmpty();

        if (Commands.FirstOrDefault(command => command.Name.Equals(commandName, StringComparison.Ordinal)) is not SocketApplicationCommand command)
        {
            throw new KeyNotFoundException($"Couldn't find a command with {nameof(commandName)}: \"{commandName}\".");
        }

        return command;
    }

    private async Task RefreshCommandsIfEmpty()
    {
        if (Commands.Count > 0) return;
        
        await Logger.LogInformation("Refreshing cached commands...", LOGGING_SOURCE);
        Commands = await SocketClient.GetGlobalApplicationCommandsAsync();
        await Logger.LogInformation("Commands cached.", LOGGING_SOURCE);        
    }

    public void Clear() => Commands = [];
}
