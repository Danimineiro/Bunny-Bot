using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class FooterAdd : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public override string CommandName { get; } = "add_footer";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["footer"] is not string footer) throw new CommandHandlerException("The given footer could not be parsed.");

        Ulid id = ServerDataService.GetGuildData(command.GetGuildID()).BirthdayModule.AddEmbedFooter(footer);

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Added the new footer {footer} with ID: {id}.");
        await DiscordClientLogger.Log($"Added the new footer {footer} with ID: {id}.", source: LogNameShort);
    }
}
