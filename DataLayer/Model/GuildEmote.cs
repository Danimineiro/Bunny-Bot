using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Emotes;

namespace DataLayer.Model;
public record GuildEmote(ulong Id, EmoteType EmoteType, string EmoteString)
{
    public ulong Id { get; private set; } = Id;
    public EmoteType EmoteType { get; set; } = EmoteType;
    public string EmoteString { get; set; } = EmoteString;
    public required DiscordGuild Guild { get; init; }
    public required DiscordUserTest Uploader { get; init; }

    public bool IsEmoteType(EmoteType type) => EmoteType.HasFlag(type);
}
