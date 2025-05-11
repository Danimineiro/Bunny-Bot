using DataLayer.Components;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal class TimeoffsetSetting : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();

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

        ulong guildId = command.GetGuildId();
        await GuildSettingsService.ChangeSettings(guildId, settings => settings.ServerTimeOffset = new(hours, minutes ?? 0, 0));

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content =
            $"""
            Successfully changed the acting timezone for the bot inside of your server.
            The bot will act as if it's current time is {GuildSettingsService.GetGuildDateTimeOffset(guildId).ToDiscordString(TimeFormat.LongDateTime)}.
            """;
        });

        await DiscordClientLogger.Log("A user changed the TimeoffsetSetting of their server", source: LogNameShort);
    }
}
