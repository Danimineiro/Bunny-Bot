using System.Collections.Concurrent;
using System.Text.Json.Serialization;

namespace DataLayer.Model.GlobalData.GlobalEmotes;

public readonly record struct ReactionEmoteDatas
{
    [JsonIgnore]
    public static Random Random { get; } = new Random();

    public ReactionEmoteDatas()
    {
        EmoteReactions = [];
        EmoteType[] types = Enum.GetValues<EmoteType>();

        int length = types.Length;
        for (int i = 1; i < length; i++)
        {
            EmoteReactions[types[i]] = [];
        }
    }

    public ConcurrentDictionary<EmoteType, List<ReactionEmote>> EmoteReactions { get; init; }

    public ReactionEmote RandomEmote(EmoteType type) => EmoteReactions[type][Random.Next(EmoteReactions[type].Count)];
}
