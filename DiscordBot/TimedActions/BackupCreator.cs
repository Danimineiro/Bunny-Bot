using DataLayer.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.TimedActions;

internal static class BackupCreator
{
    [TaskRunner(nameof(BackupCreator), hours: 5, runOnStartup: true)]
    public static async Task CreateBackup()
    {
        await Program.Services.GetRequiredService<IServerDataService>().BackupAllData();
    }
}
