using DataLayer.Model;

namespace DataLayer.Components;
public interface IGuildSettingsService
{
    public Task ChangeSettings(ulong guildId, Action<GuildSettings> changeContext);
    public async Task AppendLogMessageForGuild(ulong guildId, string message) => await ChangeSettings(guildId, settings => settings.AppendLogMessage(message));

    public IGuildSettings GetReadonlyGuildSettings(ulong guildId);
    public Task<IGuildSettings> GetReadonlyGuildSettingsAsync(ulong guildId);

    public TimeSpan GetGuildTimeOffset(ulong guildId) => GetReadonlyGuildSettings(guildId).ServerTimeOffset;
    public DateTimeOffset GetGuildDateTimeOffset(ulong guildId) => GetReadonlyGuildSettings(guildId).ServerDateTimeOffset;

    public async Task<TimeSpan> GetGuildTimeOffsetAsync(ulong guildId) => (await GetReadonlyGuildSettingsAsync(guildId)).ServerTimeOffset;
    public async Task<DateTimeOffset> GetGuildDateTimeOffsetAsync(ulong guildId) => (await GetReadonlyGuildSettingsAsync(guildId)).ServerDateTimeOffset;
}
