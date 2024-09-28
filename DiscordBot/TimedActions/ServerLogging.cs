using DataLayer.Components;
using DataLayer.Model.ServiceModules.Settings;
using Discord;

namespace DiscordBot.TimedActions;

internal static class ServerLogging
{

    [TaskRunner(hours: SettingsModule.MinimumLoggingIntervalHours)]
    public static async Task CreateLogMessages()
    {
        foreach (ulong guildID in ActiveData.LoadedServerIDs)
        {
            try
            {
                await ActiveData.GetGuildData(guildID).SettingsModule.TryPostMessages(DiscordClient.GetSocketGuild(guildID)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                await Logger.Log("An error occured while trying to post logging messages for guild with ID: {guildID}", LogSeverity.Error, ex, "Logging");
            }
        }
    }
}
