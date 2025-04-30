using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model.GlobalData.GlobalUsers;

[PrimaryKey(nameof(GuildId))]
public class DiscordGuild
{
    public ulong GuildId { get; set; }
}
