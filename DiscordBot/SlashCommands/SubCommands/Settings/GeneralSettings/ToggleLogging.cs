using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Utils;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal sealed class ToggleLogging(IDiscordClientLogger logger, IGuildSettingsService guildSettings) : IInjectableCommand<ToggleLogging>
{
    private const string LogNameShort = "Settings";
    public static string CommandName => "settings general toggle_logging";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        bool loggingEnabled = false;
        await guildSettings.ChangeSettings(guildId, settings => loggingEnabled = settings.LoggingEnabled = !settings.LoggingEnabled);

        IGuildSettings settings = await guildSettings.GetReadonlyGuildSettingsAsync(guildId);

        if (settings.LoggingEnabled && !settings.CanPostLogMessages(out string reason))
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Enabled logging, but log messages can't be posted because {reason}");
            await logger.Log($"Logging for {guildId} was enabled, but posting isn't possible because {reason}.", source: LogNameShort);
            return;
        }

        if (settings.LoggingEnabled)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Enabled logging.");
            await logger.Log($"Logging for {guildId} was enabled.", source: LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Disabled logging.");
        await logger.Log($"Logging for {guildId} was disabled.", source: LogNameShort);
    }
}
