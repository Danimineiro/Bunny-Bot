using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class DescriptionRemove : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public override string CommandName { get; } = "remove_description";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        if (parms["id"] is not string stringId) throw new CommandHandlerException("The id given could not be parsed as a string");
        if (!Ulid.TryParse(stringId, out Ulid ulid)) throw new CommandHandlerException($"Your input {stringId} could not be parsed as an Ulid");
        if (!ServerDataService.GetGuildData(command.GetGuildID()).BirthdayModule.EmbedDescriptions.TryRemove(ulid, out string? description)) throw new CommandHandlerException($"Couldn't find a description with the given ID of {ulid}");

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Successfully deleted a description with ID: {ulid}, description: {description}");
        await DiscordClientLogger.Log($"A user deleted a description with ID: {ulid}, description: {description}", source: LogNameShort);
    }
}
