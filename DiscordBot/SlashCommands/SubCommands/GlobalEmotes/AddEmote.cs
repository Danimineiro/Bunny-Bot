using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord;
using Discord.Net;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.GlobalEmotes;

internal sealed class AddEmote(IDiscordClientLogger logger, IGlobalUserService users, IDiscordClient client, IReactionEmoteService reactions) : IInjectableCommand<AddEmote, AddEmote.Parms>
{
    const string LogNameShort = "EmoteAdd";
    public static string CommandName { get; } = "emotes add";

    async Task IInjectableCommand<AddEmote, Parms>.Run(SocketSlashCommand command, Parms parms)
    {
        await command.DeferAsync(true);

        (string emoteString, Emote emote, EmoteType emoteType) = parms;

        ulong guildId = command.GetGuildId();
        try
        {
            await client.GetGuildEmote(guildId, emote.Id);
        }
        catch (HttpException ex)
        {
            if (ex.DiscordCode is DiscordErrorCode.UnknownEmoji) throw new UserErrorException("The emote you submitted couldn't be found.", "Please try again with an Emoji, that the bot has access to.");
            throw;
        }

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Found your emote: {emote}... Adding it!");

        if (reactions.IsEmotePresent(guildId, emote.Id, emoteType)) throw new UserErrorException("The given emote was already registered to the given emote type.");

        await reactions.AddEmoteToGuild(guildId, command.User.Id, emote.Id, emoteType, emoteString);
        await users.AddUploadedEmojiId(command.User.Id, emote.Id);

        await logger.Log($"Added the emote {emote.Name} to the {emoteType} section!");
        await command.ModifyOriginalResponseAsync(message => message.Content = $"Successfully added the emote {emoteString} to the {emoteType} section!");
    }

    private static void CapitalizeFirst(ref string input)
    {
        Span<char> chars = stackalloc char[Math.Min(10, input.Length)];
        ReadOnlySpan<char> inputSpan = input.AsSpan();
        inputSpan[0..1].ToUpper(chars, null);
        inputSpan[1..].CopyTo(chars[1..]);
        input = chars.ToString();
    }

    Parms IInjectableCommand<AddEmote, Parms>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["reaction_emoji"] is not string emoteString) throw new CommandHandlerException("The emote couldn't be parsed");
        if (parms["reaction_type"] is not string type) throw new CommandHandlerException("The type couldn't be parsed");
        if (!Emote.TryParse(emoteString, out Emote emote)) throw new CommandHandlerException("The emote couldn't be parsed");

        CapitalizeFirst(ref type);
        if (!Enum.TryParse(type, out EmoteType emoteType)) throw new CommandHandlerException("The type couldn't be parsed");

        return new Parms
        {
            EmoteString = emoteString,
            Emote = emote,
            EmoteType = emoteType
        };
    }

    private record Parms()
    {
        public required string EmoteString { get; init; }
        public required Emote Emote { get; init; }
        public required EmoteType EmoteType { get; init; }

        internal void Deconstruct(out string emoteString, out Emote emote, out EmoteType emoteType) =>
            (emoteString, emote, emoteType) = (EmoteString, Emote, EmoteType);
    }
}
