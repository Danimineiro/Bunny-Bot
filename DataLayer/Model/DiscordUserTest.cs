using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model;


[PrimaryKey(nameof(UserId))]
public class DiscordUserTest
{
    public ulong UserId { get; set; }

    public List<GuildServicePresence> ServicePresences { get; } = [];
}
