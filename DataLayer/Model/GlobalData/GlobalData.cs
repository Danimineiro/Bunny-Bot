using DataLayer.Model.GlobalData.GlobalEmotes;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;

namespace DataLayer.Model.GlobalData;

public record GlobalData
{
    public UserDatas UserDatas { get; init; } = new();

    public ReactionEmoteDatas ReactionEmoteData { get; init; } = new();

    public Emote RandomEmote(EmoteType type) => Emote.Parse(ReactionEmoteData.RandomEmote(type).EmoteString);

    public DiscordUser AddOrUpdateUser(ulong userID, Func<ulong, DiscordUser, DiscordUser> updateValueFactory) => UserDatas.AddOrUpdateUser(userID, updateValueFactory);
}
