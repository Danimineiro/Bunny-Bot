using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalEmotes;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using Discord.WebSocket;
using System.Collections.ObjectModel;
using System.Text;

namespace DiscordBot.SlashCommands.SubCommands.GlobalEmotes;

internal sealed class ListEmotes : ISubCommandHandler
{
    private const int DiscordNameLength = 32;

    public string SubCommandName { get; } = "list";

    public string LogNameShort { get; } = "ListEmotes";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(false);
        await command.ModifyOriginalResponseAsync(message => message.Content = EmotesString());
    }

    private static string EmotesString()
    {
        EmoteType[] emoteTypes = Enum.GetValues<EmoteType>();
        Dictionary<ulong, string> usernameDic = [];
        StringBuilder stringBuilder = new();
        StringBuilder emoteTable = new();

        Span<char> userName = stackalloc char[DiscordNameLength];

        stringBuilder.AppendLine("# All registered emotes:");

        //Skip EmoteType.Invalid
        for (int typeIndex = 1; typeIndex < emoteTypes.Length; typeIndex++)
        {
            EmoteType type = emoteTypes[typeIndex];
            ReadOnlyCollection<ReactionEmote> emotes = ActiveData.GetEmotes(type);

            if (typeIndex != 1) emoteTable.Append('\n');

            emoteTable.AppendLine($"## {type.ToString()} emotes:");
            for (int emoteIndex = 0; emoteIndex < emotes.Count; emoteIndex++)
            {
                //" [EmoteName] | [Emote] | [UploaderName]
                ReactionEmote reactionEmote = emotes[emoteIndex];
                Emote emote = Emote.Parse(reactionEmote.EmoteString);

                if (!usernameDic.TryGetValue(reactionEmote.UploaderID, out string? user))
                {
                    user = DiscordClient.Client.SocketClient.GetUser(reactionEmote.UploaderID).GlobalName;
                }

                userName.Fill(' ');
                user.AsSpan().CopyTo(userName);

                emoteTable.AppendLine($"{emote} Registrant: {userName}\tRegistered on: {reactionEmote.UploadDate.ToDiscordString()}");
            }
        }

        return stringBuilder.Append(emoteTable).ToString();
    }
}
