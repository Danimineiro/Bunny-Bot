using DataLayer.Model.Guilds.Birthdays;
using Discord;

namespace DataLayer.Components.Services.Birthdays;

public interface IBirthdayService
{
    public GuildUserBirthday? GetUserBirthday(ulong guildId, ulong userId);
    public Task SetUserBirthday(ulong guildId, ulong userId, int day, int month);
    public Task<bool> RemoveUserBirthday(ulong guildId, ulong userId);

    public Task SetUserMissingState(ulong guildId, ulong userId, bool state, bool save = true);
    public Task<ulong> GetGuildBirthdayChannelId(ulong guildId);
    public Task<bool> PostingEnabledForGuild(ulong guildId);
    public Task<TimeOnly> GuildDailyPostingTime(ulong guildId);
    public Task<DateOnly> GuildLastDayPosted(ulong guildId);

    public Task ChangeBirthdaySettings(ulong guildId, Action<GuildBirthdaySettings> changeContext);

    public Task<Color> GetRandomColor(ulong guildId);
    public Task<List<GuildUserBirthday>> GetNextBirthdays(ulong guildId);
    public Task AddEmbedSideColor(ulong guildId, Color color);
    public Task AddEmbedFormatOption(ulong guildId, GuildBirthdayFormatOptionType formatOptionType, string formatString);
    public Task<string?> GetRandomEmbedFormatString(ulong guildId, GuildBirthdayFormatOptionType formatOptionType);
    public Task<bool> TryRemoveEmbedSideColor(ulong guildId, Ulid id);
    public Task<bool> TryRemoveEmbedFormatOption(ulong guildId, Ulid id);
    public Task<List<GuildBirthdaySidebarColorOption>> GetAllSidebarColorOptions(ulong guildId);
    public IEnumerable<GuildBirthdayFormatOption> GetAllGuildBirthdayFormatOptions(ulong guildId, GuildBirthdayFormatOptionType formatOptionType);
    public Task<bool> GetUserMissingState(ulong guildId, ulong userId);
    public Task<ulong[]> GetGuildBirthdayUsersToday(ulong guildId);
    public Task SetGuildLastDayPosted(ulong guildId, DateOnly dateOnly);
    public Task<ulong?> GetGuildBirthdayRoleId(ulong guildId);
    public Task SetUsersSeen(ulong guildId, HashSet<ulong> userIds);
}
