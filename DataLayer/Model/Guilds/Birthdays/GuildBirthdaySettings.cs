using DataLayer.Model.Guilds;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataLayer.Model.Guilds.Birthdays;

[PrimaryKey(nameof(Guild) + "Id")]
public record GuildBirthdaySettings
{
    public ulong BirthdayChannelId { get; set; }
    public ulong? BirthdayTempRoleId { get; set; }
    public bool EnablePosting { get; set; }
    public TimeOnly DailyPostingTime { get; set; }
    public DateOnly LastDayPosted { get; set; }
    [ForeignKey(nameof(Guild) + "Id")] public required DiscordGuild Guild { get; init; }
}
