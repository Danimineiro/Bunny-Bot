using DataLayer;
using DataLayer.Components.Services;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Auditing;
using DataLayer.Model.Guilds.RoleManagement.AutoRemoval;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

namespace DiscordBot.TimedActions;

internal static class RoleCheckerTasks
{
    private const string LogMessageSource = "RoleChecker";
    private static IDBDiscordGuildService GuildService { get; } = Program.Services.GetRequiredService<IDBDiscordGuildService>();
    private static IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private static IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();
    private static DiscordSocketClient SocketClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    [TaskRunner(nameof(RoleCheckerTasks), hours: 1, runOnStartup: true)]
    public static async Task RemoveRolesIfRequirementsUnfulfilled()
    {
        foreach (ulong guildId in GuildService.LoadedGuildIds)
        {
            try
            {
                if (SocketClient.GetGuild(guildId) is not SocketGuild guild)
                {
                    await Logger.LogWarning($"Could not find guild with Id: {guildId}.", LogMessageSource);
                    continue;
                }

                RoleWithDependency[] dependencies = await DbContext.RoleWithDependencies
                    .Where(entity => entity.Guild.Id == guildId)
                    .Include(entity => entity.RoleDependency)
                    .ToArrayAsync();

                if (dependencies.Length == 0) continue;

                await guild.DownloadUsersAsync();

                List<AffectedUser> affectedUsers = [];
                List<Task> roleRemovalTasks = [];

                foreach (RoleWithDependency item in dependencies)
                {
                    if (guild.GetRole(item.RoleId) is not SocketRole role)
                    {
                        await Logger.LogWarning($"Could not find role with id {item.RoleId} in guild with Id: {guildId}.", LogMessageSource);
                        continue;
                    }

                    switch (item.RoleDependency.DependencyType)
                    {
                        case RoleDependencyType.Channel:

                            if (guild.GetChannel(item.RoleDependency.Snowflake) is not SocketGuildChannel channel)
                            {
                                await Logger.LogWarning($"Could not find channel with id {item.RoleDependency.Snowflake} in guild with Id: {guildId}.", LogMessageSource);
                                continue;
                            }

                            foreach (SocketGuildUser? user in role.Members)
                            {
                                if (user is null) continue;
                                if (user.GetPermissions(channel).ViewChannel) continue;

                                affectedUsers.Add(new(user, role, RoleDependencyType.Channel, channel.Mention));
                                roleRemovalTasks.Add(user.RemoveRoleAsync(role, new() { AuditLogReason = $"Lost access to {channel.Name}." }));
                            }
                            break;
                    }
                }

                if (roleRemovalTasks.Count == 0) continue;

                await Task.WhenAll(roleRemovalTasks);
                await ReportChanges(guildId, guild, affectedUsers);
            }
            catch (Exception ex)
            {
                string message = $"An error occured while trying to check roles for guild with ID: {guildId}";
                await Logger.Log(message, LogSeverity.Error, ex, LogMessageSource);

                await GuildSettingsService.AppendLogMessageForGuild(guildId, message);
            }
        }
    }

    private static async Task ReportChanges(ulong guildId, SocketGuild guild, List<AffectedUser> affectedUsers)
    {
        if (await DbContext.GuildAuditSettings.FirstOrDefaultAsync(settings => settings.Guild.Id == guildId) is AuditingSettings settings)
        {
            List<Task> loggingTasks = [];

            await settings.CanLog(guild, GuildSettingsService.OnLogChannelResolve, onCanLog: async loggingChannel =>
            {
                loggingTasks.AddRange(affectedUsers.Select(CreateEmbed).Chunk(10) // Discord Embed limit per message is 10
                    .Select(chunk => loggingChannel.SendMessageAsync(embeds: chunk)));
            });

            await Task.WhenAll(loggingTasks);
            return;
        }

        StringBuilder messageBuilder = new();
        foreach (AffectedUser user in affectedUsers)
        {
            switch (user.RoleDependencyType)
            {
                case RoleDependencyType.Channel:
                    messageBuilder.AppendLine($"{user.Mention} was no longer able to see {user.Mention} and as such their role {user.Role.Mention} was removed from them.");
                    break;
            }
        }

        await GuildSettingsService.AppendLogMessageForGuild(guildId, messageBuilder.ToString());
    }

    private static Embed CreateEmbed(AffectedUser user)
    {
        EmbedBuilder embedBuilder = new()
        {
            Author = new EmbedAuthorBuilder()
            {
                Name = user.User.GlobalName,
                IconUrl = user.User.GetDisplayAvatarUrl()
            },
            Color = user.Role.Colors.PrimaryColor,
            Title = ":notepad_spiral: Role removed",
            Description = $"{user.User.Mention} was no longer able to see {user.Mention} and as such their role {user.Role.Mention} was removed from them.",
            Timestamp = DateTime.Now
        };

        embedBuilder.AddField("User:", user.User.Mention);
        return embedBuilder.Build();
    }

    private readonly record struct AffectedUser(SocketGuildUser User, SocketRole Role, RoleDependencyType RoleDependencyType, string Mention);
}
