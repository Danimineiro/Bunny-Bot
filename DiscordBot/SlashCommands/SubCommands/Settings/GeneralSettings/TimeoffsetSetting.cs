using DataLayer.Components;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal class TimeoffsetSetting : SettingsBase
{
    public override string CommandName { get; } = "timeoffset";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["hours"] is not long hoursL) throw new CommandHandlerException("Couldn't parse the given hours.");

        int hours = Convert.ToInt32(hoursL);
        int? minutes = null;

        if (parms.TryGetValue("minutes", out object? minutesObj))
        {
            minutes = Convert.ToInt32(minutesObj);
        }

        ActiveData.GetGuildData(command.GetGuildID()).SettingsModule.ServerTimeOffset = new(hours, minutes ?? 0, 0);

        await command.ModifyOriginalResponseAsync(message =>
        {
            DateTime time = DateTime.UtcNow.Add(ActiveData.GetGuildData(command.GetGuildID()).SettingsModule.ServerTimeOffset);
            message.Content =
            $"""
            Successfully changed the acting timezone for the bot inside of your server.
            The bot will act as if it's current time is {time.ToDiscordString(TimeFormat.LongDateTime)}."
            """;
        });

        await Logger.Log("A user changed the TimeoffsetSetting of their server", source: LogNameShort);
    }
}
