using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Model.GlobalData.GlobalEmotes;

public readonly record struct ReactionEmoteDatas
{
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

    public Dictionary<EmoteType, HashSet<ReactionEmote>> EmoteReactions { get; init; }
}
