using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.Birthdays;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal class ShowTimeSettings : SettingsBase
{
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    private readonly TimeSpan day = new(1, 0, 0, 0);

    public override string CommandName { get; } = "show_time_settings";

    public override PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
    
    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildID = command.GetGuildID();

        ServerData guildData = ServerDataService.GetGuildData(guildID);
        SocketGuildUser botUser = DiscordClient.GetGuild(guildID).CurrentUser;
        BirthdayModule birthdayModule = guildData.BirthdayModule;

        TimeOnly timeNow = new(guildData.ServerDateTimeOffset.Hour, guildData.ServerDateTimeOffset.Minute, guildData.ServerDateTimeOffset.Second);
        TimeOnly birthdayPostTime = birthdayModule.DailyPostingTime;
        TimeSpan postingTime = birthdayPostTime - timeNow;

        if (postingTime <= TimeSpan.Zero)
        {
            postingTime += day;
        }

        EmbedBuilder embedBuilder = new()
        {
            Author = new()
            {
                Name = botUser.DisplayName,
                IconUrl = botUser.GetDisplayAvatarUrl()
            },
            Color = Random.Shared.NextDiscordColor(),
            Description = "Here are all the time settings",
            Timestamp = guildData.ServerDateTimeOffset,
            Fields = 
            [
                new() { Name = "Birthday daily post time", Value = birthdayModule.DailyPostingTime.ToShortTimeString() },
                new() { Name = "Birthday last post day", Value = birthdayModule.LastDayPosted.ToShortDateString() },
                new() { Name = "General timeoffset", Value = guildData.SettingsModule.ServerTimeOffset.ToString() },
                new() { Name = "Current Bot-Time UTC", Value = DateTimeOffset.UtcNow.ToString() },
                new() { Name = "Current Bot-Time", Value = DateTimeOffset.Now.ToString() },
                new() { Name = "Current Bot-Time with server offset", Value = guildData.ServerDateTimeOffset.ToString() },
                new() { Name = "Logging message interval hours", Value = guildData.SettingsModule.LoggingIntervalHours.ToString() },
                new() { Name = "Timespan till I think I should post the next birthday message", Value = postingTime.ToString() }
            ]
        };

        await command.ModifyOriginalResponseAsync(message => message.Embed = embedBuilder.Build());
    }
}
