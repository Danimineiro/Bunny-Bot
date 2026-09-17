using DataLayer.Model.Guilds;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model.Guilds.Birthdays;

[PrimaryKey(nameof(User) + "Id", nameof(Guild) + "Id")]
public record GuildUserBirthday(int Day, int Month) : IComparable<GuildUserBirthday>
{
    public int Day { get; set; } = Day;
    public int Month { get; set; } = Month;
    public bool WasMissingLastPostAttempt { get; set; }

    public required DiscordUser User { get; init; }
    public required DiscordGuild Guild { get; init; }

    public int CompareTo(GuildUserBirthday? other)
    {
        int monthComparison = Month.CompareTo(other?.Month);
        if (monthComparison != 0) return monthComparison;

        return Day.CompareTo(other?.Day);
    }
}
