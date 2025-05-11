using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal sealed class ToggleLogging : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();

    public override string CommandName { get; } = "toggle_logging";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        GuildData serverData = ServerDataService.GetGuildData(guildId);

        bool loggingEnabled = false;
        await GuildSettingsService.ChangeSettings(guildId, settings => loggingEnabled = settings.LoggingEnabled = !settings.LoggingEnabled);

        IGuildSettings settings = await GuildSettingsService.GetReadonlyGuildSettingsAsync(guildId);

        if (settings.LoggingEnabled && !settings.CanPostLogMessages(out string reason))
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Enabled logging, but log messages can't be posted because {reason}");
            await DiscordClientLogger.Log($"Logging for {guildId} was enabled, but posting isn't possible because {reason}.", source: LogNameShort);
            return;
        }

        if (settings.LoggingEnabled)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Enabled logging.");
            await DiscordClientLogger.Log($"Logging for {guildId} was enabled.", source: LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Disabled logging.");
        await DiscordClientLogger.Log($"Logging for {guildId} was disabled.", source: LogNameShort);
    }
}
