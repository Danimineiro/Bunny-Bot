using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey("GuildId")]
public class AutoRemovalSettings
{
    public required DiscordGuild Guild { get; init; }
    public bool AutoRemovalEnabled { get; set; } = false;
}
