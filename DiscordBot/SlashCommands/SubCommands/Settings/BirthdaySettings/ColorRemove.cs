using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class ColorRemove : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();
    public override string CommandName { get; } = "remove_color";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["id"] is not string stringId) throw new CommandHandlerException("The id given could not be parsed as a string");
        if (!Ulid.TryParse(stringId, out Ulid ulid)) throw new CommandHandlerException($"Your input {stringId} could not be parsed as an Ulid");
        if (!ServerDataService.GetGuildData(command.GetGuildID()).BirthdayModule.EmbedSidebarColors.TryRemove(ulid, out Color color)) throw new CommandHandlerException($"Couldn't find a color with the given ID of {ulid}");

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Successfully deleted a color with ID: {ulid}, color: {color}, (R: {color.R:000}, G: {color.G:000}, B: {color.B:000})");
        await DiscordClientLogger.Log($"A user deleted a color with ID: {ulid}, color: {color}, (R: {color.R:000}, G: {color.G:000}, B: {color.B:000})", source: "ColorDel");
    }
}
