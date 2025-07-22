using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataLayer.Model;
[PrimaryKey(nameof(Guild) + "Id")]
public class AuditingSettings
{
    [ForeignKey(nameof(Guild) + "Id")] public required DiscordGuild Guild { get; init; }
    public ulong? LoggingChannelID { get; set; }
    public bool ShouldBeLogging { get; set; }

    public bool CanLog => ShouldBeLogging && LoggingChannelID != null;
}
