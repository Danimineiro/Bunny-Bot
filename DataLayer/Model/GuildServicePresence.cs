using DataLayer.Model.GlobalData.GlobalUsers;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;

[PrimaryKey(nameof(GuildServicePresenceId))]
public class GuildServicePresence
{
    public ulong GuildServicePresenceId { get; set; }

    public ulong GuildId { get; set; }

    public ulong UserId { get; set; }

    public required DiscordGuild Guild { get; set; }
    public required DiscordUserTest DiscordUser { get; set; }

    public ServicePresence ServicePresence { get; set; }
}
