using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

public record GuildServicePresence(ServicePresence ServicePresence)
{
    public Ulid Id { get; set; } = Ulid.NewUlid();
    public required DiscordGuild Guild { get; set; }
    public required DiscordUser DiscordUser { get; set; }

    public ServicePresence ServicePresence { get; set; } = ServicePresence;
}
