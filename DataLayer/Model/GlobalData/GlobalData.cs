using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Emotes;
using Discord;

namespace DataLayer.Model.GlobalData;

public sealed class GlobalData
{
    public UserDatas UserDatas { get; init; } = new();

    public ReactionEmoteDatas ReactionEmoteData { get; init; } = new();

    public Emote RandomEmote(EmoteType type) => Emote.Parse(ReactionEmoteData.RandomEmote(type).EmoteString);
}
