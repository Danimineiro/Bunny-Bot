using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalEmotes;
using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.CommandHandlers;

internal class AddEmote : ICommandHandler
{
    public string CommandName => "add_emote";

    public string LogNameShort => "EmoteAdd";

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.RespondAsync("Attempting to add the emote...");

        if (parms["reaction_emoji"] is not string emoji) throw new CommandHandlerException("The emoji couldn't be parsed ;w;");
        if (parms["reaction_type"] is not string type) throw new CommandHandlerException("The type couldn't be parsed ;w;");
        if (!Emote.TryParse(emoji, out Emote emote)) throw new CommandHandlerException("The emoji couldn't be parsed ;w;");

        ToUpper(ref type);
        if (!Enum.TryParse(type, out EmoteType emoteType)) throw new CommandHandlerException("The type couldn't be parsed ;w;");

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Found your emote: {emote}... Adding it!");

        if (command.GuildId is not ulong guildID) throw new CommandHandlerException("");

        ReactionEmote reactionEmote = new() { EmoteID = emote.Id, EmoteString = emoji, UploaderID = command.User.Id };
        ActiveDatas.GlobalData.ReactionEmoteData.EmoteReactions[emoteType].Add(reactionEmote);
        ActiveDatas.GlobalData.UserDatas.DiscordUsers[command.User.Id].UploadedEmoji.Add(emote.Id);

        await ActiveDatas.SaveGlobalData();

        await Logger.Log($"Added the emote {emoji} to the {type} section!");
        await command.ModifyOriginalResponseAsync(message => message.Content = $"Successfully added the emote {emoji} to the {type} section!");
    }

    private static void ToUpper(ref string input)
    {
        Span<char> chars = stackalloc char[Math.Min(10, input.Length)];
        ReadOnlySpan<char> inputSpan = input.AsSpan();
        input.AsSpan(0, 1).ToUpper(chars, null);

        int count = input.Length;
        for (int i = 1; i < count; i++)
        {
            chars[i] = inputSpan[i];
        }

        input = chars.ToString();
    }
}
