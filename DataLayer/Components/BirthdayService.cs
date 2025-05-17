using DataLayer.Model;
using Discord;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Components;
public class BirthdayService(DiscordDbContext dbContext, IDiscordClientLogger logger, IDBDiscordGuildService guildService, IGlobalUserService userService) : IBirthdayService
{
    private DiscordDbContext DbContext { get; } = dbContext;
    private IDBDiscordGuildService GuildService { get; } = guildService;
    private IGlobalUserService UserService { get; } = userService;
    private IDiscordClientLogger Logger { get; } = logger;

    public Color GetRandomColor(ulong guildId)
    {
        List<GuildBirthdaySidebarColorOption> options = GuildService.GetGuild(guildId).GuildBirthdaySidebarColorOptions;

        if (options.Count == 0) return Random.Shared.NextDiscordColor();

        return options[Random.Shared.Next(options.Count)].Color;
    }

    private GuildBirthdaySettings GetGuildBirthdaySettings(ulong guildId) => GuildService.GetGuild(guildId).GuildBirthdaySettings;

    public async Task ChangeBirthdaySettings(ulong guildId, Action<GuildBirthdaySettings> changeContext)
    {
        changeContext(GetGuildBirthdaySettings(guildId));
        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"Saved birthday settings for guild with Id: {guildId}.", "BDSettings");
    }

    public ulong GetGuildBirthdayChannelId(ulong guildId) => GetGuildBirthdaySettings(guildId).BirthdayChannelId;
    public TimeOnly GuildDailyPostingTime(ulong guildId) => GetGuildBirthdaySettings(guildId).DailyPostingTime;
    public DateOnly GuildLastDayPosted(ulong guildId) => GetGuildBirthdaySettings(guildId).LastDayPosted;
    public bool PostingEnabledForGuild(ulong guildId) => GetGuildBirthdaySettings(guildId).EnablePosting;

    public GuildUserBirthday? GetUserBirthday(ulong guildId, ulong userId) => DbContext.Find<GuildUserBirthday>(userId, guildId);

    public async Task SetUserBirthday(ulong guildId, ulong userId, int day, int month)
    {
        if (await DbContext.FindAsync<GuildUserBirthday>(userId, guildId) is GuildUserBirthday birthday)
        {
            birthday.Day = day;
            birthday.Month = month;

            await DbContext.SaveChangesAsync();
            await Logger.LogInformation($"Changed birthday for user with Id: {userId} in guild with id: {guildId}.", "BDSettings");
            return;
        }

        DiscordGuild guild = GuildService.GetGuild(guildId);
        DiscordUser user = await UserService.GetOrCreateUser(userId);

        DbContext.Add(new GuildUserBirthday(day, month) { Guild = guild, User = user });

        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"Added birthday for user with Id: {userId} in guild with id: {guildId}.", "BDSettings");
    }

    public async Task<bool> RemoveUserBirthday(ulong guildId, ulong userId)
    {
        if (await DbContext.FindAsync<GuildUserBirthday>(userId, guildId) is not GuildUserBirthday birthday)
        {
            await Logger.LogInformation($"Tried to remove birthday for user with Id: {userId} in guild with id: {guildId}, but it couldn't be found.", "BDSettings");
            return false;
        }

        DbContext.Remove(birthday);

        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"Removed birthday for user with Id: {userId} in guild with id: {guildId}.", "BDSettings");
        return true;
    }

    public async Task<bool> GetUserMissingState(ulong guildId, ulong userId)
    {
        if (await DbContext.FindAsync<GuildUserBirthday>(userId, guildId) is GuildUserBirthday birthday) return birthday.WasMissingLastPostAttempt;

        return false;
    }

    public async Task SetUserMissingState(ulong guildId, ulong userId, bool state)
    {
        if (await DbContext.FindAsync<GuildUserBirthday>(userId, guildId) is not GuildUserBirthday birthday) return;

        if (birthday.WasMissingLastPostAttempt == state) return;
        birthday.WasMissingLastPostAttempt = state;

        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"Changed birthday missing state for user with Id: {userId} in guild with id: {guildId} to {state}.", "BDSettings");
    }

    public async Task<List<GuildUserBirthday>> GetNextBirthdays(ulong guildId)
    {
        DateTimeOffset dateTimeOffset = DateTimeOffset.UtcNow + GuildService.GetGuild(guildId).GuildSettings.ServerTimeOffset;

        if (GuildDailyPostingTime(guildId).ToTimeSpan() < dateTimeOffset.TimeOfDay)
        {
            dateTimeOffset.AddDays(1);
        }

        int day = dateTimeOffset.Day;
        int month = dateTimeOffset.Month;
        KeyValuePair<DayMonthRecord, List<GuildUserBirthday>> aggregate = await GetAggregate(guildId, day, month).ConfigureAwait(false);

        if (aggregate.Equals(default(KeyValuePair<DayMonthRecord, List<GuildUserBirthday>>))) aggregate = await GetAggregate(guildId, 1, 1).ConfigureAwait(false);
        if (aggregate.Equals(default(KeyValuePair<DayMonthRecord, List<GuildUserBirthday>>))) return [];

        return aggregate.Value;
    }

    private async Task<KeyValuePair<DayMonthRecord, List<GuildUserBirthday>>> GetAggregate(ulong guildId, int day, int month)
    {
        await Logger.LogInformation($"Accumulating Birthdays for guild with id {guildId}.", "BDSettings");

        // TODO: When switching away from SQLLite, making the order happen server side, by pushing the enumerable after Order.
        return DbContext.GuildUserBirthdays
                .Where(birthday => birthday.Guild.Id == guildId && birthday.Month >= month && birthday.Day >= day).AsEnumerable()
                .Order()
                .AggregateBy
                (
                    birthday => new DayMonthRecord(birthday.Day, birthday.Month),
                    record => new List<GuildUserBirthday>(), AddToList
                ).FirstOrDefault();
    }

    private static List<GuildUserBirthday> AddToList(List<GuildUserBirthday> list, GuildUserBirthday birthday)
    {
        list.Add(birthday);
        return list;
    }

    public async Task AddEmbedSideColor(ulong guildId, Color color)
    {
        DbContext.Add(new GuildBirthdaySidebarColorOption(color) { Guild = GuildService.GetGuild(guildId) });
        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"Added an random birthday color: {color} for guild with id: {guildId}.", "BDSettings");
    }

    public async Task<bool> TryRemoveEmbedSideColor(ulong guildId, Ulid id)
    {
        if (await DbContext.GuildBirthdaySidebarColorOptions.SingleOrDefaultAsync(entity => entity.Id == id) is not GuildBirthdaySidebarColorOption option)
        {
            await Logger.LogInformation($"Couldn't find Color with Id: {id} to delete for guild with Id: {guildId}.", "BDSettings");
            return false;
        }

        DbContext.Remove(option);

        await DbContext.SaveChangesAsync();

        await Logger.LogInformation($"Color with Id: {id} deleted for guild with Id: {guildId}.", "BDSettings");
        return true;
    }

    public List<GuildBirthdaySidebarColorOption> GetAllSidebarColorOptions(ulong guildId) => GuildService.GetGuild(guildId).GuildBirthdaySidebarColorOptions;

    public async Task AddEmbedFormatOption(ulong guildId, GuildBirthdayFormatOptionType formatOptionType, string formatString)
    {
        DbContext.Add(new GuildBirthdayFormatOption(formatString, formatOptionType) { Guild = GuildService.GetGuild(guildId) });

        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"Added a {nameof(GuildBirthdayFormatOption)} of type: {formatOptionType} to guild with Id: {guildId}.", "BDSettings");
    }

    public async Task<bool> TryRemoveEmbedFormatOption(ulong guildId, Ulid id)
    {
        if (await DbContext.GuildBirthdayFormatOptions.SingleOrDefaultAsync(entity => entity.Id == id) is not GuildBirthdayFormatOption option)
        {
            await Logger.LogInformation($"Couldn't find {nameof(GuildBirthdayFormatOption)} with Id: {id} to delete for guild with Id: {guildId}.", source: "BDSettings");
            return false;
        }

        DbContext.Remove(option);
        await DbContext.SaveChangesAsync();
        await Logger.LogInformation($"{nameof(GuildBirthdayFormatOption)} with Id: {id} deleted for guild with Id: {guildId}.", source: "BDSettings");
        return true;
    }

    public IEnumerable<GuildBirthdayFormatOption> GetAllGuildBirthdayFormatOptions(ulong guildId, GuildBirthdayFormatOptionType formatOptionType)
        => GuildService.GetGuild(guildId).GuildBirthdayFormatOptions.Where(option => option.FormatOptionType == formatOptionType);

    public async Task<string?> GetRandomEmbedFormatString(ulong guildId, GuildBirthdayFormatOptionType formatOptionType)
    {
        GuildBirthdayFormatOption[] entries = await DbContext.GuildBirthdayFormatOptions.Where(option => option.Guild.Id == guildId && option.FormatOptionType == formatOptionType).ToArrayAsync();
        if (entries.Length == 0) return null;

        return entries[Random.Shared.Next(entries.Length)].FormatString;
    }

    public ulong[] GetGuildBirthdayUsersToday(ulong guildId) => [.. GuildService.GetGuild(guildId).UserBirthdays.Select(birthday => birthday.User.Id)];

    public async Task SetGuildLastDayPosted(ulong guildId, DateOnly dateOnly) => await ChangeBirthdaySettings(guildId, settings => settings.LastDayPosted = dateOnly);

    private readonly record struct DayMonthRecord(int Day, int Month);
}
