using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Utils;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class SetPostTime(IDiscordClientLogger logger, IGuildSettingsService guilds, IBirthdayService birthdays) : IInjectableCommand<SetPostTime>
{
    private const string LogNameShort = "Settings";
    public static string CommandName => "settings birthdays post_time";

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
        TimeOnly dailyPostingTime = new(hours, minutes ?? 0);
        await birthdays.ChangeBirthdaySettings(guildId, settings =>
        {
            settings.DailyPostingTime = dailyPostingTime;
        });

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content =
            $"""
            Successfully set the daily post time for the server.
            The bot will post daily at: {dailyPostingTime}. It is currently {guilds.GetGuildDateTimeOffset(guildId).ToDiscordString(TimeFormat.ShortTime)}.
            """;
        });

        await logger.Log("A user changed the daily birthday posting time of their server", source: LogNameShort);
    }
}
