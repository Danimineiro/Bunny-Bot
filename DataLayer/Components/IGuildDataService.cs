using DataLayer.Model;
using System.Diagnostics.CodeAnalysis;

namespace DataLayer.Components;
public interface IGuildDataService
{
    IEnumerable<ulong> LoadedGuildIds { get; }

    Task AppendLogMessageForGuild(ulong guildId, string message);
    Task BackupAllData();
    GuildData GetGuildData(ulong guildId);
    bool HasDataForGuild(ulong guildId);
    Task LoadAll();
    Task LoadGuildDatas();
    Task SaveAll();
    Task SaveServerData(ulong serverId, GuildData data);
    Task SaveServerData(ulong serverId);
    Task SaveServerDatas();
    bool TryAddServer(ulong serverId, GuildData data);
    bool TryGetGuildData(ulong guildId, [NotNullWhen(true)] out GuildData? data);
}
