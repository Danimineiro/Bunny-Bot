using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Utils;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AuditingSettings;

internal class ToggleAuditing(IDiscordClientLogger logger, IMessageLoggingService messageLogging) : IInjectableCommand<ToggleAuditing>
{
    private const string LogNameShort = "AS_Toggle";
    public static string CommandName => "settings auditing toggle_auditing";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();
        bool loggingEnabled = false;
        await messageLogging.ChangeAuditingSettings(guildId, settings =>
        {
            loggingEnabled = settings.ShouldBeLogging = !settings.ShouldBeLogging;
        });

        if (loggingEnabled)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Enabled auditing.");
            await logger.Log($"Auditing for {guildId} was enabled.", source: LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Disabled auditing.");
        await logger.Log($"Auditing for {guildId} was disabled.", source: LogNameShort);
    }
}
