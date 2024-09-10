using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalEmotes;
using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.SlashCommands;

internal sealed class ListEmotes : ICommandHandler
{
    private const int DiscordNameLength = 32;
    private const int ColumnCount = 2;

    public string CommandName { get; } = "list_emotes";

    public string LogNameShort { get; } = "ListEmotes";

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await Task.CompletedTask;
    }

    private static string EmotesString()
    {
        EmoteType[] emoteTypes = Enum.GetValues<EmoteType>();
        StringBuilder stringBuilder = new();

        Dictionary<ulong, string> usernameDic = [];

        stringBuilder.AppendLine("Listing all registered emoji: ");

        StringBuilder emoteTable = new();

        Span<char> emoteTableLine = stackalloc char[DiscordNameLength * 2 + ColumnCount * 3 + 1];
        Span<char> emoteName = emoteTableLine.Slice(2, DiscordNameLength);
        Span<char> userName = emoteTableLine.Slice(DiscordNameLength + 5, DiscordNameLength);

        for (int typeIndex = 0; typeIndex < emoteTypes.Length; typeIndex++)
        {
            ReadOnlyCollection<ReactionEmote> emotes = ActiveData.GetEmotes(emoteTypes[typeIndex]);

            for (int emoteIndex = 0; emoteIndex < emotes.Count; emoteIndex++)
            {
                //" [EmoteName] | [Emote] | [UploaderName]
                ReactionEmote reactionEmote = emotes[emoteIndex];
                Emote emote = Emote.Parse(reactionEmote.EmoteString);

                emoteTableLine.Fill(' ');
                emote.Name.CopyTo(emoteName);

                if (!usernameDic.TryGetValue(reactionEmote.UploaderID, out string? user))
                {
                    user = DiscordClient.Client.SocketClient.GetUser(reactionEmote.UploaderID).GlobalName;
                }

                userName.Fill(' ');
                user.CopyTo(userName);

                emoteTable.AppendLine(emoteTableLine.ToString());
            }

        }

        return stringBuilder.Append(emoteTable).ToString();
    }
}
