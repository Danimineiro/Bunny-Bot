using DataLayer.Model.ServiceModules;
using Discord;

namespace DataLayer.Model;

public readonly record struct ServerData
{
    public required long ServerID { get; init; }

    public required ReactionRoleModule ReactionRoleModule { get; init; } = new();

    public required ImageModule ImageModule { get; init; } = new();

    public required BirthdayModule BirthdayModule { get; init; }

    public ServerData(long serverID) => ServerID = serverID;
}
