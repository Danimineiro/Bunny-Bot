using DataLayer.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.TimedActions;

internal static class BackupCreator
{
    public static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    [TaskRunner(nameof(BackupCreator), hours: 5, runOnStartup: true)]
    public static async Task CreateBackup()
    {
        await ServerDataService.BackupAllData(DiscordClientLogger);
    }
}
