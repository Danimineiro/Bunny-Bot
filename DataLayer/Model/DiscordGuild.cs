namespace DataLayer.Model;

public record DiscordGuild
{
    public ulong Id { get; private init; }

    public List<GuildEmote> GuildEmotes { get; } = [];

    public DiscordGuild(ulong Id)
    {
        this.Id = Id;
        GuildSettings = new() { Guild = this };
    }

    public GuildSettings GuildSettings { get; private init; }

    public List<GuildImage> GuildImages { get; } = [];
}
