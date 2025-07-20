using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.AuditingSettings;

internal class ToggleAuditing : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IMessageLoggingService MessageLoggingService { get; } = Program.Services.GetRequiredService<IMessageLoggingService>();
    private IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();

    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public string CommandName { get; } = "toggle_auditing";
    public string LogNameShort { get; } = "AS_Toggle";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerData;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();
        bool loggingEnabled=false;
        await MessageLoggingService.ChangeAuditingSettings(guildId, settings =>
        {
            loggingEnabled= settings.ShouldBeLogging = !settings.ShouldBeLogging;
        });
        


        if (loggingEnabled)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Enabled auditing.");
            await DiscordClientLogger.Log($"Auditing for {guildId} was enabled.", source: LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Disabled auditing.");
        await DiscordClientLogger.Log($"Auditing for {guildId} was disabled.", source: LogNameShort);
    }
}
