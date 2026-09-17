using DataLayer.Model.Guilds;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataLayer.Model.Guilds.Generic;

public record GuildServicePresence(ServicePresence ServicePresence)
{
    public Ulid Id { get; set; } = Ulid.NewUlid();
    public required DiscordGuild Guild { get; set; }

    // Had accidentally set the field to "DiscordUser" when creating the Databases
    [ForeignKey("DiscordUserId")] public required DiscordUser User { get; set; }

    public ServicePresence ServicePresence { get; set; } = ServicePresence;
}
