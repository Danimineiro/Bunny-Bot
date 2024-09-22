using DataLayer.Model.ServiceModules.Birthdays;
using DataLayer.Model.ServiceModules.Images;
using DataLayer.Model.ServiceModules.ReactionRoles;
using DataLayer.Model.ServiceModules.Settings;
using System.Text.Json.Serialization;

namespace DataLayer.Model;

public sealed class ServerData()
{
    public required ulong ServerID { get; init; }

    public ReactionRoleModule ReactionRoleModule { get; init; } = new();

    public ImageModule ImageModule { get; init; } = new();

    public BirthdayModule BirthdayModule { get; init; } = new();

    public SettingsModule SettingsModule { get; init; } = new();

    [JsonIgnore]
    public DateTimeOffset ServerDateTimeOffset => DateTimeOffset.UtcNow.Add(SettingsModule.ServerTimeOffset);
}
