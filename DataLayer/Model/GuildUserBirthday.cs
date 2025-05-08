using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

//[PrimaryKey(nameof(DiscordUser) + nameof(DiscordUser) + "Id", nameof(DiscordGuild) + nameof(DiscordGuild) + "Id")]
public record GuildUserBirthday(int Day, int Month)
{
    public ulong Id { get; set; }

    public int Day { get; set; } = Day;
    public int Month { get; set; } = Month;

    public required DiscordUser User { get; init; }
    public required DiscordGuild Guild { get; init; }
}
