using DataLayer.Components;

namespace DiscordBot.TimedActions;

internal static class BackupCreator
{
    [TaskRunner(hours: 5)]
    public static async Task CreateBackup()
    {
        await ActiveData.BackupAllData();
    }
}
