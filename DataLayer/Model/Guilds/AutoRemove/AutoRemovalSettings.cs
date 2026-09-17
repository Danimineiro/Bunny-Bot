using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model.Guilds.AutoRemove;

[PrimaryKey("GuildId")]
public class AutoRemovalSettings
{
    public required DiscordGuild Guild { get; init; }
    public bool AutoRemovalEnabled { get; set; } = false;
    public AutoRemoveLoggingType LoggingType { get; set; } = AutoRemoveLoggingType.Disabled;
    public ulong AutoRemoveLoggingChannel { get; set; } = 0L;
}
