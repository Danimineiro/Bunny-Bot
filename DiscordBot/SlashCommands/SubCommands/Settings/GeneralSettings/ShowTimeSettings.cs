using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal class ShowTimeSettings(DiscordSocketClient client, IGuildSettingsService settings, IBirthdayService birthdays) : IInjectableCommand<ShowTimeSettings>
{
    private readonly TimeSpan day = new(1, 0, 0, 0);

    public static string CommandName => "settings general show_time_settings";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        SocketGuildUser botUser = client.GetGuild(guildId).CurrentUser;

        DateTimeOffset guildDateTimeOffset = settings.GetGuildDateTimeOffset(guildId);

        TimeOnly birthdayPostTime = await birthdays.GuildDailyPostingTime(guildId);
        DateOnly lastPostingDay = await birthdays.GuildLastDayPosted(guildId);

        TimeOnly timeNow = new(guildDateTimeOffset.Hour, guildDateTimeOffset.Minute, guildDateTimeOffset.Second);
        TimeSpan postingTime = birthdayPostTime - timeNow;

        if (postingTime <= TimeSpan.Zero) postingTime += day;

        IGuildSettings guildSettings = settings.GetReadonlyGuildSettings(guildId);

        EmbedBuilder embedBuilder = new()
        {
            Author = new()
            {
                Name = botUser.DisplayName,
                IconUrl = botUser.GetDisplayAvatarUrl()
            },
            Color = Random.Shared.NextDiscordColor(),
            Description = "Here are all the time settings",
            Timestamp = DateTimeOffset.UtcNow,
            Fields =
            [
                new() { Name = "Birthday daily post time", Value = birthdayPostTime.ToShortTimeString() },
                new() { Name = "Birthday last post day", Value =  lastPostingDay.ToShortDateString() },
                new() { Name = "General timeoffset", Value = guildSettings.ServerTimeOffset.ToString() },
                new() { Name = "Current UTC Time", Value = DateTimeOffset.UtcNow.ToString() },
                new() { Name = "Current Bot-Time", Value = DateTimeOffset.Now.ToString() },
                new() { Name = "Logging message interval hours", Value = guildSettings.LoggingIntervalHours.ToString() },
                new() { Name = "Timespan till I think I should post the next birthday message", Value = postingTime.ToString() }
            ]
        };

        await command.ModifyOriginalResponseAsync(message => message.Embed = embedBuilder.Build());
    }
}
