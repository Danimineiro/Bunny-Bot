using DataLayer.Model;
using System.Diagnostics.CodeAnalysis;

namespace DataLayer.Components;
public interface IServerDataService
{
    IEnumerable<ulong> LoadedServerIDs { get; }

    void AddOrCreateBirthdayEntryInGuild(int month, int day, ulong guildID, params ulong[] userIDs);
    void AppendLogMessageForGuild(ulong guildID, ReadOnlySpan<char> message);
    Task BackupAllData();
    ServerData GetGuildData(ulong guildID);
    DateTimeOffset GetTimeOffset(ServerData guildData);
    bool HasDataForGuild(ulong guildId);
    Task LoadAll();
    Task LoadServerDatas();
    void RemoveBirthdayEntryInGuild(ulong guildID, params ulong[] userIDs);
    Task SaveAll();
    Task SaveServerData(ServerData data);
    Task SaveServerData(ulong serverID);
    Task SaveServerDatas();
    bool TryAddServer(ulong serverID, ServerData data);
    bool TryGetGuildData(ulong guildID, [NotNullWhen(true)] out ServerData? data);
}
