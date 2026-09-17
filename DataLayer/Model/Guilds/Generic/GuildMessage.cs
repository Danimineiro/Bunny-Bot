namespace DataLayer.Model.Guilds.Generic;

public record GuildMessage(ulong Id)
{
    public ulong Id { get; private init; } = Id;
    public required GuildChannel Channel { get; init; }
}
