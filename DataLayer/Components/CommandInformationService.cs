using Discord.WebSocket;

namespace DataLayer.Components;

public class CommandInformationService(DiscordSocketClient socketClient, IDiscordClientLogger logger) : ICommandInformationService
{
    private const string LOGGING_SOURCE = "CMD_INFO";

    private DiscordSocketClient SocketClient { get; } = socketClient;
    private IDiscordClientLogger Logger { get; } = logger;

    private IReadOnlyCollection<SocketApplicationCommand> Commands { get; set; } = [];

    public async Task<SocketApplicationCommand> GetCommandWithName(string commandName)
    {
        if (Commands.Count == 0)
        {
            await Logger.LogInformation("Refreshing cached commands...", LOGGING_SOURCE);
            Commands = await SocketClient.GetGlobalApplicationCommandsAsync();
            await Logger.LogInformation("Commands cached.", LOGGING_SOURCE);
        }

        if (Commands.FirstOrDefault(command => command.Name.Equals(commandName, StringComparison.Ordinal)) is not SocketApplicationCommand command)
        {
            throw new KeyNotFoundException($"Couldn't find a command with {nameof(commandName)}: \"{commandName}\".");
        }

        return command;
    }
}
