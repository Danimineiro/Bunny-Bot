using DataLayer.Components;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;

namespace DataLayer.Model.ServiceModules.Emotes;

public sealed class ReactionEmoteModule
{
    private IDiscordClientLogger DiscordClientLogger { get; }

    public ReactionEmoteModule(IDiscordClientLogger logger)
    {
        DiscordClientLogger = logger;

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
        lock (EmoteReactions[type])
        {
            int count = EmoteReactions[type].Count;
            if (count == 0)
            {
                DiscordClientLogger.Log($"Expected an Emoji, but list for {type} was empty.", Discord.LogSeverity.Warning, source: "RandomEmote").Wait();
                return ReactionEmote.Empty;
            }

            return EmoteReactions[type][Random.Shared.Next(count)];
        }
    }

    public ReadOnlyCollection<ReactionEmote> GetAllEmotesForType(EmoteType type)
    {
        lock (EmoteReactions[type])
        {
            return EmoteReactions[type].AsReadOnly();
        }
    }

    public bool Contains(ulong emoteId, EmoteType type)
    {
        lock (EmoteReactions[type])
        {
            return EmoteReactions[type].Any(emote => emote.EmoteID == emoteId);
        }
    }

    public void Add(EmoteType type, ReactionEmote emote)
    {
        lock (EmoteReactions[type])
        {
            EmoteReactions[type].Add(emote);
        }
    }
}
