namespace DataLayer.Model;

public record DiscordUserTest(ulong Id)
{
    public ulong Id { get; private set; } = Id;

    public List<GuildEmote> UploadedEmotes { get; } = [];
    public List<GuildServicePresence> ServicePresences { get; } = [];
}
