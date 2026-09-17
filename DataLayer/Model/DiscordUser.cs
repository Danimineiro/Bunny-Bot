using DataLayer.Model.Guilds;
using DataLayer.Model.Guilds.Birthdays;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Model.Guilds.Generic;
using DataLayer.Model.Guilds.Images;

namespace DataLayer.Model;

public record DiscordUser(ulong Id)
{
    public ulong Id { get; private set; } = Id;

    public DateTime LastSeen { get; set; } = DateTime.UtcNow;

    public List<GuildImage> UploadedImages { get; } = [];
    public List<GuildEmote> UploadedEmotes { get; } = [];
    public List<GuildUserBirthday> SetBirthdays { get; } = [];
    public List<GuildServicePresence> ServicePresences { get; } = [];

    public GuildServicePresence? GetServicePresence(DiscordGuild guild)
    {
        return ServicePresences.Find(presence => presence.Guild == guild);
    }
}

public static class DiscordUserHelper
{
    public static string Mention(this DiscordUser user) => $"<@{user.Id}>";
}
