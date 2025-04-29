using DataLayer.Components;
using DataLayer.Model.ServiceModules.Settings;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.TimedActions;

internal static class ServerLogging
{
    private static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private static IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();


    [TaskRunner(nameof(ServerLogging), hours: SettingsModule.MinimumLoggingIntervalHours)]
    public static async Task CreateLogMessages()
    {
        foreach (ulong guildID in ServerDataService.LoadedServerIDs)
        {
            try
            {
                await ServerDataService.GetGuildData(guildID).SettingsModule.TryPostMessages(DiscordClient.GetGuild(guildID)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                await DiscordClientLogger.Log($"An error occured while trying to post logging messages for guild with ID: {guildID}", LogSeverity.Error, ex, "Logging");
            }
        }
    }
}
