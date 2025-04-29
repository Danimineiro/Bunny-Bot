using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class DescriptionAdd : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public override string CommandName { get; } = "add_description";

    public async override Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["description"] is not string description) throw new CommandHandlerException("The given description could not be parsed.");

        Ulid id = ServerDataService.GetGuildData(command.GetGuildID()).BirthdayModule.AddEmbedDescription(description);

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Added the new description {description} with ID: {id}.");
        await DiscordClientLogger.Log($"Added the new description {description} with ID: {id}.", source: LogNameShort);
    }
}
