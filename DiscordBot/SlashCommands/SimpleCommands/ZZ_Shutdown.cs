using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SimpleCommands;
internal class ZZ_Shutdown : ICommandHandler
{
    public string CommandName { get; } = "shutdown";
    public string LogNameShort { get; } = "Shutdown";

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;
    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    private IShutdownService ShutdownService { get; } = Program.Services.GetRequiredService<IShutdownService>();
    private IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.RespondAsync("Shutting down the bot. See you around, buddy..", ephemeral: true);
        await Logger.LogInformation($"Bot shutdown initiated by user with id: {command.User.Id}...", LogNameShort);
        await ShutdownService.Shutdown();
    }
}
