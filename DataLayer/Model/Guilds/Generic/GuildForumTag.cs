using DataLayer.Model.Guilds.UserLogs;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataLayer.Model.Guilds.Generic;

public class GuildForumTag(ulong forumTagId)
{
    public Ulid Id { get; private init; } = Ulid.NewUlid();

    [ForeignKey(nameof(Guild) + "Id")]
    public required DiscordGuild Guild { get; init; }
    public ulong ForumTagId { get; set; } = forumTagId;
    public required AccessRestriction TagRestriction { get; set; }
}
