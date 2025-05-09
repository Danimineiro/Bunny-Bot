using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.Emotes;
using DataLayer.Model.ServiceModules.Settings;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

internal sealed class ToggleLogging : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();

    public override string CommandName { get; } = "toggle_logging";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();
        
        GuildData serverData = ServerDataService.GetGuildData(guildId);
        SettingsModule settingsModule = serverData.SettingsModule;
        settingsModule.LoggingEnabled = !settingsModule.LoggingEnabled;

        if (settingsModule.LoggingEnabled && !settingsModule.CanPostLogMessages(out string reason))
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Enabled logging, but log messages can't be posted because {reason}");
            await DiscordClientLogger.Log($"Someone tried to enable logging for guild with ID {guildId}, but posting isn't possible because {reason}.", source: LogNameShort);
            return;
        }

        if (settingsModule.LoggingEnabled)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"Enabled logging {ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy)}");
            await DiscordClientLogger.Log($"Logging for {guildId} was enabled.", source: LogNameShort);
            return;
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Disabled logging. \n-# Did you dislike our messages? {ReactionEmoteService.RandomEmote(guildId, EmoteType.Sad)}");
        await DiscordClientLogger.Log($"Logging for {guildId} was disabled.", source: LogNameShort);
    }
}
