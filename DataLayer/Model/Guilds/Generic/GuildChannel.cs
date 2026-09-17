using Discord;

namespace DataLayer.Model.Guilds.Generic;

public record GuildChannel(ulong Id)
{
    public ulong Id { get; private init; } = Id;
    public required ChannelType ChannelType { get; init; }
    public required DiscordGuild Guild { get; init; }
}
