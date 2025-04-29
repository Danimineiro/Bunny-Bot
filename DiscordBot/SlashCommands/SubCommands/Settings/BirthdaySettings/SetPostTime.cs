using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class SetPostTime : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();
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

        ServerData serverData = ServerDataService.GetGuildData(command.GetGuildID());
        TimeOnly timeOnly = new(hours, minutes ?? 0);
        serverData.BirthdayModule.DailyPostingTime = timeOnly;

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content =
            $"""
            Successfully set the daily post time for the server.
            The bot will post daily at: {timeOnly}. It is currently {serverData.ServerDateTimeOffset.ToDiscordString(TimeFormat.ShortTime)}.
            """;
        });

        await DiscordClientLogger.Log("A user changed the daily birthday posting time of their server", source: LogNameShort);
    }
}
