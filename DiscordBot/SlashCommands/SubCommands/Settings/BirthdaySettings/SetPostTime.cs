using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class SetPostTime : SettingsBase
{
    public override string CommandName { get; } = "post_time";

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

        ServerData serverData = ActiveData.GetGuildData(command.GetGuildID());
        TimeOnly timeOnly = new(hours, minutes ?? 0);
        serverData.BirthdayModule.DailyPostingTime = timeOnly.Add(-DateTimeOffset.Now.Offset);

        await command.ModifyOriginalResponseAsync(message =>
        {
            DateTime postingTimeToday = serverData.BirthdayModule.GetPostingTimeToday(serverData.SettingsModule.ServerTimeOffset);

            message.Content =
            $"""
            Successfully set the daily post time for the server.
            The bot will post daily at: {postingTimeToday.ToDiscordString(TimeFormat.ShortTime)}.
            """;
        });

        await Logger.Log("A user changed the daily birthday posting time of their server", source: LogNameShort);
    }
}
