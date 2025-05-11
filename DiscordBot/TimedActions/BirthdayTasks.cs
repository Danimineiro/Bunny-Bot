using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.ServiceModules.Birthdays;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.TimedActions;

internal static class BirthdayTasks
{
    private const string LogMessageSource = "Birthdays";
    private static IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static IGlobalUserService UserService { get; } = Program.Services.GetRequiredService<IGlobalUserService>();
    private static IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private static IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();

    [TaskRunner(nameof(BirthdayTasks), minutes: 1)]
    public static async Task TryPostBirthdayMessages()
    {
        foreach (ulong guildID in ServerDataService.LoadedGuildIds)
        {
            try
            {
                await PostBirthdayMessagesForServer(guildID).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                string message = $"An error occured while trying to post birthday messages for guild with ID: {guildID}";
                await DiscordClientLogger.Log(message, LogSeverity.Error, ex, LogMessageSource);

                await ServerDataService.AppendLogMessageForGuild(guildID, message);
            }
        }
    }

    public static async Task<string?> ForcePostForServer(ulong guildID) => await PostBirthdayMessagesForServer(guildID, true);

    private static async Task<string?> PostBirthdayMessagesForServer(ulong guildId, bool force = false)
    {
        GuildData serverData = ServerDataService.GetGuildData(guildId);
        BirthdayModule birthdayModule = serverData.BirthdayModule;

        DateTimeOffset guildDateTimeOffset = GuildSettingsService.GetGuildDateTimeOffset(guildId);
        if (!force && !CanPostToday(guildDateTimeOffset, serverData)) return string.Empty;
        if (!birthdayModule.TryGetBirthday(guildDateTimeOffset.Month, guildDateTimeOffset.Day, out Birthday birthday)) return "No birthdays today.";

        await DiscordClientLogger.Log($"Checking for Birthday messages to post in guild {guildId}...", source: LogMessageSource);
        
        DiscordSocketClient socketClient = Program.Services.GetRequiredService<DiscordSocketClient>();
        if (socketClient.GetGuild(guildId) is not SocketGuild socketGuild)
        {
            string missingServerMessage = $"Tried to check for birthdays in the loaded guild with ID {guildId}, but couldn't get the guild from the SocketClient?";

            if (socketClient.Guilds.Any(guild => guild.Id == guildId))
            {
                missingServerMessage = $"Tried to check for birthdays in the loaded guild with ID {guildId}, but the guild wasn't present in the collection of guilds the bot is present in.";
            }

            await DiscordClientLogger.Log(missingServerMessage, LogSeverity.Warning, source: LogMessageSource);
            birthdayModule.LastDayPosted = new(guildDateTimeOffset.Year, guildDateTimeOffset.Month, guildDateTimeOffset.Day);
            await ServerDataService.SaveServerData(guildId, serverData);
            return missingServerMessage;
        }

        if (birthdayModule.BirthdayChannelID == 0) return "Birthday channel is not set";
        SocketTextChannel socketTextChannel = socketGuild.GetTextChannel(birthdayModule.BirthdayChannelID);
        using IDisposable disposable = socketTextChannel.EnterTypingState();

        await foreach (IReadOnlyCollection<IMessage>? collection in socketTextChannel.GetMessagesAsync(5))
        {
            if (collection == null || force) continue;

            foreach (IMessage message in collection)
            {
                if (!PostedMessagesToday(guildDateTimeOffset, message)) continue;

                await DiscordClientLogger.Log($"Already posted Birthdaymessages for Server with ID {guildId} today... Skipping", source: LogMessageSource);
                birthdayModule.LastDayPosted = new(guildDateTimeOffset.Year, guildDateTimeOffset.Month, guildDateTimeOffset.Day);
                return string.Empty;
            }
        }
        ;

        Embed[] embeds = await CreateBirtdayEmbeds(birthdayModule, birthday, socketGuild);
        for (int i = 0; i < embeds.Length; i++)
        {
            await socketTextChannel.SendMessageAsync(embed: embeds[i]);
        }

        birthdayModule.LastDayPosted = new(guildDateTimeOffset.Year, guildDateTimeOffset.Month, guildDateTimeOffset.Day);

        string successMessage = $"Posted {embeds.Length} Birthdaymessages for Server with ID {guildId}";
        await DiscordClientLogger.Log(successMessage, source: LogMessageSource);
        await ServerDataService.SaveServerData(guildId, serverData);
        return successMessage;
    }

    private static bool CanPostToday(DateTimeOffset date, GuildData serverData)
    {
        BirthdayModule birthdayModule = serverData.BirthdayModule;
        if (date.TimeOfDay < birthdayModule.DailyPostingTime.ToTimeSpan()) return false;
        if (birthdayModule.LastDayPosted >= new DateOnly(date.Year, date.Month, date.Day)) return false;

        return true;
    }

    public static async Task<Embed[]> CreateBirtdayEmbeds(BirthdayModule birthdayModule, Birthday birthday, SocketGuild socketGuild)
    {
        HashSet<ulong> birthdayUserIDs = birthday.UserIDs;
        List<SocketGuildUser> birthdayUsers = [];

        foreach (ulong userID in birthdayUserIDs)
        {
            if (socketGuild.GetUser(userID) is SocketGuildUser user)
            {
                birthdayUsers.Add(user);
                continue;
            }

            string missingUserMessage = $"User with ID {userID} wasn't present in the server when trying to post their birthday message.";
            await ServerDataService.AppendLogMessageForGuild(socketGuild.Id, missingUserMessage);
            await DiscordClientLogger.Log(missingUserMessage, source: LogMessageSource);

            if (birthdayModule.AddMissingUser(userID)) continue;

            string deletingUserMessage = $"User with ID {userID} wasn't present in the server for over a year... Deleting entry.";
            await ServerDataService.AppendLogMessageForGuild(socketGuild.Id, deletingUserMessage);
            await DiscordClientLogger.Log(deletingUserMessage, source: LogMessageSource);

            birthdayModule.RemoveExistingUserBirthdays(userID);
            await UserService.RemoveServicePresence(userID, socketGuild.Id, ServicePresence.BirthdayModule);
        }

        return [.. birthdayUsers.Select(user =>
        {
            EmbedBuilder embed = new()
            {
                Author = new()
                {
                    Name = user?.DisplayName ?? "Missing User",
                    IconUrl = user?.GetDisplayAvatarUrl() ?? string.Empty
                },
                Color = birthdayModule.RandomColor,
                Title = birthdayModule.RandomTitle,
                Description = string.Format(birthdayModule.RandomDescription, user?.Mention ?? "a missing user"),
                Footer = new() { Text = birthdayModule.RandomFooter }
            };

            return embed.Build();
        })];
    }

    private static bool PostedMessagesToday(DateTimeOffset date, IMessage message)
    {
        DiscordSocketClient discordClient = Program.Services.GetRequiredService<DiscordSocketClient>();
        DateTimeOffset messageTime = message.CreatedAt.ToOffset(date.Offset);
        return message.Author.Id == discordClient.CurrentUser.Id && (messageTime.Month, messageTime.Day) == (date.Month, date.Day);
    }
}
