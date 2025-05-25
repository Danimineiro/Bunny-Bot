using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.TimedActions;

internal static class ServerLogging
{
    private static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private static IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private static IDBDiscordGuildService GuildService { get; } = Program.Services.GetRequiredService<IDBDiscordGuildService>();
    private static DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();


    [TaskRunner(nameof(ServerLogging), hours: 1)]
    public static async Task CreateLogMessages()
    {
        foreach (ulong guildID in GuildService.LoadedGuildIds)
        {
            try
            {
                IGuildSettings guildSettings = await GuildSettingsService.GetReadonlyGuildSettingsAsync(guildID);

                await guildSettings.TryPostMessages(DiscordClient.GetGuild(guildID));
                await DbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                await DiscordClientLogger.Log($"An error occured while trying to post logging messages for guild with ID: {guildID}", LogSeverity.Error, ex, "Logging");
            }
        }
    }
}
