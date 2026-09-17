using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Birthdays;
using DataLayer.Model.Guilds.Generic;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.TimedActions;

internal static class BirthdayTasks
{
    private const string LogMessageSource = "Birthdays";
    private static IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private static IGlobalUserService UserService { get; } = Program.Services.GetRequiredService<IGlobalUserService>();
    private static IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private static IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();
    private static IDBDiscordGuildService GuildService { get; } = Program.Services.GetRequiredService<IDBDiscordGuildService>();
    private static bool IsBunnyBotBirthdayToday => DateOnly.FromDateTime(DateTime.UtcNow) == new DateOnly(DateTime.UtcNow.Year, BunnyBotBirthday.Month, BunnyBotBirthday.Day);
    public static DateOnly BunnyBotBirthday { get; } = new(2023, 01, 20);

    [TaskRunner(nameof(BirthdayTasks), minutes: 1)]
    public static async Task TryPostBirthdayMessages()
    {
        foreach (ulong guildID in GuildService.LoadedGuildIds)
        {
            try
            {
                await PostBirthdayMessagesForServer(guildID).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                string message = $"An error occured while trying to post birthday messages for guild with ID: {guildID}";
                await Logger.Log(message, LogSeverity.Error, ex, LogMessageSource);

                await GuildSettingsService.AppendLogMessageForGuild(guildID, message);
            }
        }
    }

    public static async Task<string?> ForcePostForServer(ulong guildID) => await PostBirthdayMessagesForServer(guildID, true);

    private static async Task<string?> PostBirthdayMessagesForServer(ulong guildId, bool force = false)
    {
        if (!force && !await CanPostToday(guildId)) return string.Empty;

        DiscordSocketClient socketClient = Program.Services.GetRequiredService<DiscordSocketClient>();
        if (socketClient.GetGuild(guildId) is not SocketGuild socketGuild) return await CreateMissingGuildMessage(guildId, socketClient);

        await RemoveBirthdayRoleFromMembers(socketGuild);

        ulong birthdayChannelId = await BirthdayService.GetGuildBirthdayChannelId(guildId);
        if (birthdayChannelId == 0) return "Birthday channel is not set";

        DateTimeOffset guildDateTimeOffset = GuildSettingsService.GetGuildDateTimeOffset(guildId);
        DateOnly currentDay = new(guildDateTimeOffset.Year, guildDateTimeOffset.Month, guildDateTimeOffset.Day);

        ulong[] userIds = await BirthdayService.GetGuildBirthdayUsersToday(guildId);
        if (userIds.Length == 0 && !IsBunnyBotBirthdayToday)
        {
            await BirthdayService.SetGuildLastDayPosted(guildId, currentDay);
            return "No birthdays today."; 
        }

        SocketGuildUser[] socketGuildUsers = await GetOrMarkMissingGuildBirthdayUsers(userIds, socketGuild).ToArrayAsync();
        if (socketGuildUsers.Length == 0 && !IsBunnyBotBirthdayToday)
        {
            await Logger.LogInformation($"All users that registered their birthday for today in guild with id: {guildId} are no longer present in the guild.", LogMessageSource);
            await GuildSettingsService.AppendLogMessageForGuild(guildId, "All users that registered their birthday for today are no longer present.");

            await BirthdayService.SetGuildLastDayPosted(guildId, currentDay);
            return "All users that registered their birthday for today are no longer present.";
        }

        await AddSocketRoleToMembers(socketGuild, socketGuildUsers);

        await Logger.Log($"Checking for Birthday messages to post in guild {guildId}...", source: LogMessageSource);

        SocketTextChannel socketTextChannel = socketGuild.GetTextChannel(birthdayChannelId);
        using IDisposable disposable = socketTextChannel.EnterTypingState();

        await foreach (IReadOnlyCollection<IMessage>? collection in socketTextChannel.GetMessagesAsync(5))
        {
            if (collection == null || force) continue;

            foreach (IMessage message in collection)
            {
                if (!PostedMessagesToday(guildDateTimeOffset, message)) continue;

                await Logger.LogInformation($"Already posted Birthdaymessages for Server with ID {guildId} today... Skipping", LogMessageSource);
                await BirthdayService.SetGuildLastDayPosted(guildId, currentDay);
                return string.Empty;
            }
        }

        await MentionBirthdayRoleInChannel(socketGuild, socketTextChannel);
        List<Task> tasks = await CreateAndSendEmbedTasks(socketGuildUsers, socketGuild, socketTextChannel);

        tasks.Add(BirthdayService.SetGuildLastDayPosted(guildId, currentDay));

        await Task.WhenAll(tasks);
        string successMessage = $"Posted Birthdaymessages for Server with ID {guildId}";
        await Logger.LogInformation(successMessage, LogMessageSource);
        return successMessage;
    }

    private static async Task MentionBirthdayRoleInChannel(SocketGuild socketGuild, SocketTextChannel socketTextChannel)
    {
        if (await GetGuildTempBirthdayRole(socketGuild) is not SocketRole socketRole) return;

        await socketTextChannel.SendMessageAsync(socketRole.Mention, allowedMentions: new(AllowedMentionTypes.Roles));
    }

    private static async Task AddSocketRoleToMembers(SocketGuild socketGuild, SocketGuildUser[] socketGuildUsers)
    {
        if (await GetGuildTempBirthdayRole(socketGuild) is not SocketRole socketRole) return;

        List<Task> tasks = [];

        foreach (SocketGuildUser member in socketGuildUsers)
        {
            tasks.Add(member.AddRoleAsync(socketRole));
        }

        await Task.WhenAll(tasks);
        await Logger.LogInformation($"Added role with id: {socketRole.Id} to birthday having guild members in guild with id: {socketGuild.Id}.", LogMessageSource);
    }

    private static async Task RemoveBirthdayRoleFromMembers(SocketGuild socketGuild)
    {
        if (await GetGuildTempBirthdayRole(socketGuild) is not SocketRole socketRole) return;

        List<Task> tasks = [];

        foreach (SocketGuildUser? member in socketRole.Members)
        {
            tasks.Add(member.RemoveRoleAsync(socketRole));
        }

        await Task.WhenAll(tasks);
        await Logger.LogInformation($"Removed role with id: {socketRole.Id} from {tasks.Count} guild members in guild with id: {socketGuild.Id}.", LogMessageSource);
    }

    private static async Task<List<Task>> CreateAndSendEmbedTasks(SocketGuildUser[] socketGuildUsers, SocketGuild socketGuild, SocketTextChannel socketTextChannel)
    {
        List<Task> tasks = [];
        await foreach ((Embed embed, SocketGuildUser? user) in CreateBirtdayEmbeds(socketGuildUsers, socketGuild))
        {
            List<ulong> mentionedUser = [];
            if (user is not null)
            {
                mentionedUser.Add(user.Id);
            }

            tasks.Add(socketTextChannel.SendMessageAsync(allowedMentions: new() { UserIds = mentionedUser }, embed: embed));
        }

        return tasks;
    }

    private static async Task<SocketRole?> GetGuildTempBirthdayRole(SocketGuild socketGuild)
    {
        if (await BirthdayService.GetGuildBirthdayRoleId(socketGuild.Id) is not ulong birthdayRoleId) return null;
        
        SocketRole? socketRole = socketGuild.GetRole(birthdayRoleId);
        if (socketRole is not null) return socketRole;
        
        await Logger.LogWarning($"Birthday role with id: {birthdayRoleId} for guild with id: {socketGuild.Id} was configured, but could not be found.", LogMessageSource);
        return null;
    }

    private static async Task<string> CreateMissingGuildMessage(ulong guildId, DiscordSocketClient socketClient)
    {
        DateTimeOffset guildDateTimeOffset = GuildSettingsService.GetGuildDateTimeOffset(guildId);

        string missingServerMessage = $"Tried to check for birthdays in the loaded guild with ID {guildId}, but couldn't get the guild from the SocketClient?";

        if (socketClient.Guilds.Any(guild => guild.Id == guildId))
        {
            missingServerMessage = $"Tried to check for birthdays in the loaded guild with ID {guildId}, but the guild wasn't present in the collection of guilds the bot is present in.";
        }

        await Logger.LogWarning(missingServerMessage, LogMessageSource);
        await BirthdayService.SetGuildLastDayPosted(guildId, new DateOnly(guildDateTimeOffset.Year, guildDateTimeOffset.Month, guildDateTimeOffset.Day));

        return missingServerMessage;
    }

    private static async Task<bool> CanPostToday(ulong guildId)
    {
        DateTimeOffset guildDateTimeOffset = GuildSettingsService.GetGuildDateTimeOffset(guildId);
        TimeOnly dailyPostingTime = await BirthdayService.GuildDailyPostingTime(guildId);
        if (guildDateTimeOffset.TimeOfDay < dailyPostingTime.ToTimeSpan()) return false;
        
        DateOnly guildLastDayPosted = (await BirthdayService.GuildLastDayPosted(guildId));
        if (guildLastDayPosted >= new DateOnly(guildDateTimeOffset.Year, guildDateTimeOffset.Month, guildDateTimeOffset.Day)) return false;

        return true;
    }

    public static async IAsyncEnumerable<EmbedInfo> CreateBirtdayEmbeds(SocketGuildUser[] socketGuildUsers, SocketGuild guild)
    {
        ulong guildId = guild.Id;

        foreach (SocketGuildUser user in socketGuildUsers)
        {
            EmbedBuilder embed = new()
            {
                Author = new()
                {
                    Name = user?.DisplayName ?? "Missing User",
                    IconUrl = user?.GetDisplayAvatarUrl() ?? string.Empty
                },
                Color = await BirthdayService.GetRandomColor(guildId),
                Title = await BirthdayService.GetRandomEmbedFormatString(guildId, GuildBirthdayFormatOptionType.Title) ?? "Happy birthday",
                Description = string.Format(await BirthdayService.GetRandomEmbedFormatString(guildId, GuildBirthdayFormatOptionType.Description) ?? "It's {0}s birthday!", user?.Mention ?? "a missing user"),
                Footer = new() { Text = await BirthdayService.GetRandomEmbedFormatString(guildId, GuildBirthdayFormatOptionType.Footer) ?? "I hope you have a wonderful day!" }
            };

            yield return new (embed.Build(), user);
        }

        if (!IsBunnyBotBirthdayToday) yield break;

        int botAge = DateTime.UtcNow.Year - BunnyBotBirthday.Year;
        SocketGuildUser botUser = guild.CurrentUser;
        EmbedBuilder botUserEmbed = new()
        {
            Author = new()
            {
                Name = botUser?.DisplayName ?? "Missing User",
                IconUrl = botUser?.GetDisplayAvatarUrl() ?? string.Empty
            },
            Color = await BirthdayService.GetRandomColor(guildId),
            Title = await BirthdayService.GetRandomEmbedFormatString(guildId, GuildBirthdayFormatOptionType.Title) ?? "Happy birthday",
            Description = string.Format(await BirthdayService.GetRandomEmbedFormatString(guildId, GuildBirthdayFormatOptionType.Description) ?? "It's {0}s birthday!", botUser?.Mention ?? "a missing user"),
            Footer = new() { Text = $"Huh, wait... I've been doing this for {botAge} years now? Is this my purpose? Time sure flies doesn't it? All these birthdays day in and day out. Thank you all for witnessing me <3" }
        };

        botUserEmbed.Description += "\nWait, that's.. me?";

        yield return new(botUserEmbed.Build(), botUser);
    }

    private static async IAsyncEnumerable<SocketGuildUser> GetOrMarkMissingGuildBirthdayUsers(IEnumerable<ulong> birthdayUserIds, SocketGuild guild)
    {
        ulong guildId = guild.Id;

        foreach (ulong userId in birthdayUserIds)
        {
            if (guild.GetUser(userId) is SocketGuildUser user)
            {
                yield return user;
                continue;
            }

            string missingUserMessage = $"User with ID {userId} wasn't present in the server when trying to post their birthday message.";
            await GuildSettingsService.AppendLogMessageForGuild(guildId, missingUserMessage);
            await Logger.Log(missingUserMessage, source: LogMessageSource);

            if (await BirthdayService.GetUserMissingState(guildId, userId))
            {
                string deletingUserMessage = $"User with ID {userId} wasn't present in the server for over a year... Deleting entry.";
                await GuildSettingsService.AppendLogMessageForGuild(guildId, deletingUserMessage);
                await Logger.Log(deletingUserMessage, source: LogMessageSource);

                await BirthdayService.RemoveUserBirthday(guildId, userId);
                await UserService.RemoveServicePresence(userId, guildId, ServicePresence.BirthdayModule);
                continue;
            }

            await BirthdayService.SetUserMissingState(guildId, userId, true);
        }

        yield break;
    }

    private static bool PostedMessagesToday(DateTimeOffset date, IMessage message)
    {
        DiscordSocketClient discordClient = Program.Services.GetRequiredService<DiscordSocketClient>();
        DateTimeOffset messageTime = message.CreatedAt.ToOffset(date.Offset);
        return message.Author.Id == discordClient.CurrentUser.Id && (messageTime.Month, messageTime.Day) == (date.Month, date.Day);
    }

    public record EmbedInfo(Embed Embed, SocketGuildUser? User);
}
