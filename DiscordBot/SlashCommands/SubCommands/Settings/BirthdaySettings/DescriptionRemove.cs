using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class DescriptionRemove : SettingsBase
{
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public override string CommandName { get; } = "remove_description";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        if (parms["id"] is not string stringId) throw new CommandHandlerException("The id given could not be parsed as a string");
        if (!Ulid.TryParse(stringId, out Ulid ulid)) throw new CommandHandlerException($"Your input {stringId} could not be parsed as an Ulid");
        if (!await BirthdayService.TryRemoveEmbedFormatOption(guildId, ulid)) throw new CommandHandlerException($"Couldn't find a description with the given ID of {ulid}");

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Successfully deleted a description with ID: {ulid}.");
    }
}
