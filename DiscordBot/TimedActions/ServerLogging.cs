using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Generic;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DiscordBot.TimedActions;

internal static class ServerLogging
{
    private static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private static IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private static IDBDiscordGuildService GuildService { get; } = Program.Services.GetRequiredService<IDBDiscordGuildService>();
    private static DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();


    [TaskRunner(nameof(ServerLogging), hours: 1, runOnStartup:true)]
    public static async Task CreateLogMessages()
    {
        foreach (ulong guildID in GuildService.LoadedGuildIds)
        {
            try
            {
                IGuildSettings guildSettings = await GuildSettingsService.GetReadonlyGuildSettingsAsync(guildID);
                if (DiscordClient.GetGuild(guildID) is not SocketGuild guild)
                {
                    await DiscordClientLogger.LogWarning($"Could not find guild with id: {guildID}.", "Logging");
                    continue;
                }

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
