using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class SetPostTime : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();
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

        ulong guildId = command.GetGuildId();
        TimeOnly dailyPostingTime = new(hours, minutes ?? 0);
        await BirthdayService.ChangeBirthdaySettings(guildId, settings =>
        {
            settings.DailyPostingTime = dailyPostingTime;
        });

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content =
            $"""
            Successfully set the daily post time for the server.
            The bot will post daily at: {dailyPostingTime}. It is currently {GuildSettingsService.GetGuildDateTimeOffset(guildId).ToDiscordString(TimeFormat.ShortTime)}.
            """;
        });

        await DiscordClientLogger.Log("A user changed the daily birthday posting time of their server", source: LogNameShort);
    }
}
