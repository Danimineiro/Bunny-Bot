using DataLayer.Model.ServiceModules;
using Discord;

namespace DataLayer.Model;

public readonly record struct ServerData()
{
    public required ulong ServerID { get; init; }

    public ReactionRoleModule ReactionRoleModule { get; init; } = new();

    public ImageModule ImageModule { get; init; } = new();

    public BirthdayModule BirthdayModule { get; init; } = new();

    public UserModule UserModule { get; init; } = new();
}
