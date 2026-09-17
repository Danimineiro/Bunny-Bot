using DataLayer.Model.Guilds.Generic;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataLayer.Model.Guilds.UserLogs;

[PrimaryKey($"{nameof(Message)}Id")]
public class GuildUserRestrictionLogEntry
{
    [ForeignKey($"{nameof(Message)}Id")]
    public required GuildMessage Message { get; init; }
    public required string CurrentDisplayName { get; init; }
    public AccessRestriction Restriction { get; init; }
    public required DateTimeOffset TimeStamp { get; init; }
    public required DiscordGuild Guild { get; init; }
    public required DiscordUser User { get; init; }
}
