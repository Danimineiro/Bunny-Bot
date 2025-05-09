using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class TitleAdd : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();

    public override string CommandName { get; } = "add_title";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["title"] is not string title) throw new CommandHandlerException("The given title could not be parsed.");

        Ulid id = ServerDataService.GetGuildData(command.GetGuildId()).BirthdayModule.AddEmbedTitle(title);

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Added the new title {title} with ID: {id}.");
        await DiscordClientLogger.Log($"Added the new title {title} with ID: {id}.", source: LogNameShort);
    }
}
