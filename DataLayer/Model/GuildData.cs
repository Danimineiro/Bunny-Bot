using DataLayer.Model.ServiceModules.Birthdays;
using DataLayer.Model.ServiceModules.Settings;
using System.Text.Json.Serialization;

namespace DataLayer.Model;

public sealed class GuildData
{
    public required ulong ServerID { get; init; }

    public BirthdayModule BirthdayModule { get; init; } = new();
}
