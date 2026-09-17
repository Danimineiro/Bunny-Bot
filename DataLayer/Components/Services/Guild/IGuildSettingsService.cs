using DataLayer.Model.Guilds.Generic;
using Discord;
using Discord.WebSocket;

namespace DataLayer.Components.Services.Guild;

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

    public async Task<(bool canPost, string reason)> CanPostLogMessages(ulong guildId)
    {
        IGuildSettings settings = await GetReadonlyGuildSettingsAsync(guildId);
        bool canPost = settings.CanPostLogMessages(out string reason);
        return (canPost, reason);
    }

    public async Task OnLogChannelResolve(bool shouldBeLogging, SocketGuild guild, IChannel? logChannel)
    {
        if (shouldBeLogging)
        {

            if (logChannel == null)
            {
                await AppendLogMessageForGuild(guild.Id, $"The defined logging channel for Guild {guild.Id} does not exist!");
                return;
            }
            if (logChannel is not IMessageChannel)
            {

                await AppendLogMessageForGuild(guild.Id, $"The defined logging channel for Guild {guild.Id} is not a IMessageChannel, or something else has gone wrong in our logging!");
            }
        }
    }
}
