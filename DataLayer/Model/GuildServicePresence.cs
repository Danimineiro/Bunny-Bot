using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey("GuildId", "DiscordUserId")]
public record GuildServicePresence(ServicePresence ServicePresence)
{
    public required DiscordGuild Guild { get; set; }
    public required DiscordUser DiscordUser { get; set; }

    public ServicePresence ServicePresence { get; set; } = ServicePresence;
}
