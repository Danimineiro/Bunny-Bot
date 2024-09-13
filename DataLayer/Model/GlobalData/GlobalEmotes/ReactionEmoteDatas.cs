using DataLayer.Components;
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

    public ReactionEmote RandomEmote(EmoteType type)
    {
        int count = EmoteReactions[type].Count;
        if (count == 0) 
        {
            Logger.Log($"Expected an Emoji, but list for {type} was empty.", Discord.LogSeverity.Warning, source: "RandomEmote").Wait();
            return ReactionEmote.Empty; 
        }

        return EmoteReactions[type][Random.Next(count)];
    }
}
