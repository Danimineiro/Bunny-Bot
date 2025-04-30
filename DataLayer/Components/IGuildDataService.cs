using DataLayer.Model;
using System.Diagnostics.CodeAnalysis;

namespace DataLayer.Components;
public interface IGuildDataService
{
    IEnumerable<ulong> LoadedGuildIDs { get; }

    void AddOrCreateBirthdayEntryInGuild(int month, int day, ulong guildID, params ulong[] userIDs);
    void AppendLogMessageForGuild(ulong guildID, ReadOnlySpan<char> message);
    Task BackupAllData();
    GuildData GetGuildData(ulong guildID);
    DateTimeOffset GetTimeOffset(GuildData guildData);
    bool HasDataForGuild(ulong guildId);
    Task LoadAll();
    Task LoadServerDatas();
    void RemoveBirthdayEntryInGuild(ulong guildID, params ulong[] userIDs);
    Task SaveAll();
    Task SaveServerData(GuildData data);
    Task SaveServerData(ulong serverID);
    Task SaveServerDatas();
    bool TryAddServer(ulong serverID, GuildData data);
    bool TryGetGuildData(ulong guildID, [NotNullWhen(true)] out GuildData? data);
}
