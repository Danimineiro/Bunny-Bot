using DataLayer.Model.GlobalData.GlobalUsers;

namespace DataLayer.Model;

public record GuildServicePresence(ServicePresence ServicePresence)
{
    public ulong Id { get; private set; }

    public required DiscordGuild Guild { get; set; }
    public required DiscordUserTest DiscordUser { get; set; }

    public ServicePresence ServicePresence { get; set; } = ServicePresence;
}
