using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SimpleCommands;

public class ZZ_Shutdown(IShutdownService shutdownService, IDiscordClientLogger logger) : IInjectableCommand<ZZ_Shutdown>
{
    public static string CommandName { get; } = "shutdown";
    const string LogNameShort = "Shutdown";

    bool IInjectableCommand.IsGlobalCommand => false;

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.RespondAsync("Shutting down the bot. See you around, buddy..", ephemeral: true);
        await logger.LogInformation($"Bot shutdown initiated by user with id: {command.User.Id}...", LogNameShort);
        await shutdownService.Shutdown();
    }
}
