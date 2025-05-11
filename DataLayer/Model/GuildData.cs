using DataLayer.Model.ServiceModules.Birthdays;

namespace DataLayer.Model;

public sealed class GuildData
{
    public BirthdayModule BirthdayModule { get; init; } = new();
}
