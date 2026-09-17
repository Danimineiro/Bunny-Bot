using DataLayer.Model.Guilds.Generic;
using Microsoft.EntityFrameworkCore;

namespace DataLayer.Model.Guilds.UserLogs;

[PrimaryKey($"{nameof(Guild)}Id", $"{nameof(User)}Id")]
public record GuildUserInformation
{
    public GuildChannel? UserLogChannel { get; set; }
    public required DiscordGuild Guild { get; init; }
    public required DiscordUser User { get; init; }
}
