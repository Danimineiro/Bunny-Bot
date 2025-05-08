using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey(nameof(User) + "Id", nameof(Guild) + "Id")]
public record GuildUserBirthday(int Day, int Month)
{
    public int Day { get; set; } = Day;
    public int Month { get; set; } = Month;
    public bool WasMissingLastPostAttempt { get; set; }

    public required DiscordUser User { get; init; }
    public required DiscordGuild Guild { get; init; }
}
