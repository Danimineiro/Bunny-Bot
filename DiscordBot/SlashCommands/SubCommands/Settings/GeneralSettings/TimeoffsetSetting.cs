using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Utils;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal class TimeoffsetSetting(IDiscordClientLogger logger, IGuildSettingsService settings) : IInjectableCommand<TimeoffsetSetting>
{
    private const string LogNameShort = "Settings";
    public static string CommandName => "settings general timeoffset";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["hours"] is not long hoursL) throw new CommandHandlerException("Couldn't parse the given hours.");

        int hours = Convert.ToInt32(hoursL);
        int? minutes = null;

        if (parms.TryGetValue("minutes", out object? minutesObj))
        {
            minutes = Convert.ToInt32(minutesObj);
        }

        ulong guildId = command.GetGuildId();
        await settings.ChangeSettings(guildId, settings => settings.ServerTimeOffset = new(hours, minutes ?? 0, 0));

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content =
            $"""
            Successfully changed the acting timezone for the bot inside of your server.
            - Current Time UTC: `{DateTimeOffset.UtcNow:t}`
            - Current Time Bot: `{settings.GetGuildDateTimeOffset(guildId):t}`
            """;
        });

        await logger.Log("A user changed the TimeoffsetSetting of their server", source: LogNameShort);
    }
}
