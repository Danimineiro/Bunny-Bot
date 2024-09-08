using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Birthdays;
using DataLayer.Model.ServiceModules.Images;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;

namespace DataLayer.Model;

public readonly record struct ServerData()
{
    public required ulong ServerID { get; init; }

    public ReactionRoleModule ReactionRoleModule { get; init; } = new();

    public ImageModule ImageModule { get; init; } = new();

    public BirthdayModule BirthdayModule { get; init; } = new();
}
