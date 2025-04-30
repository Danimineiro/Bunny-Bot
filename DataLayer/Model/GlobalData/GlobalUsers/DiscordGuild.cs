namespace DataLayer.Model.GlobalData.GlobalUsers;

public record DiscordGuild(ulong Id)
{
    public ulong Id { get; private set; } = Id;

    public List<GuildEmote> GuildEmotes { get; } = [];
}
