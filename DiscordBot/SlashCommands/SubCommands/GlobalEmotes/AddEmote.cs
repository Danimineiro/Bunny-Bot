using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Emotes;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using ReactionEmote = DataLayer.Model.ServiceModules.Emotes.ReactionEmote;

namespace DiscordBot.SlashCommands.SubCommands.GlobalEmotes;

internal sealed class AddEmote : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGlobalUserService UserService { get; } = Program.Services.GetRequiredService<IGlobalUserService>();
    private IDiscordClient DiscordClient { get; } = Program.Services.GetRequiredService<IDiscordClient>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();

    public string CommandName { get; } = "add";

    public string LogNameShort { get; } = "EmoteAdd";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerData;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["reaction_emoji"] is not string emoji) throw new CommandHandlerException("The emote couldn't be parsed");
        if (parms["reaction_type"] is not string type) throw new CommandHandlerException("The type couldn't be parsed");
        if (!Emote.TryParse(emoji, out Emote emote)) throw new CommandHandlerException("The emote couldn't be parsed");
        
        ulong guildID = command.GetGuildID();
        try
        {
            await DiscordClient.GetGuildEmote(guildID, emote.Id);
        }
        catch (HttpException ex)
        {
            if (ex.DiscordCode == DiscordErrorCode.UnknownEmoji) throw new CommandHandlerException("The emote couldn't be found in the server you are in");
            throw;
        }

        CapitalizeFirst(ref type);
        if (!Enum.TryParse(type, out EmoteType emoteType)) throw new CommandHandlerException("The type couldn't be parsed");

        await command.ModifyOriginalResponseAsync(message => message.Content = $"Found your emote: {emote}... Adding it!");

        ReactionEmote reactionEmote = new() { EmoteID = emote.Id, EmoteString = emoji, UploaderID = command.User.Id };
        GuildData guildDate = ServerDataService.GetGuildData(guildID);

        ReactionEmoteModule reactionEmoteData = guildDate.ReactionEmoteData;
        if (reactionEmoteData.Contains(emote.Id, emoteType)) throw new CommandHandlerException("The given emote was already registered to the given emote type.");

        reactionEmoteData.Add(emoteType, reactionEmote);
        UserService.AddUploadedEmojiId(command.User.Id, emote.Id);

        await DiscordClientLogger.Log($"Added the emote {emoji} to the {type} section!");
        await command.ModifyOriginalResponseAsync(message => message.Content = $"Successfully added the emote {emoji} to the {type} section!");
    }

    private static void CapitalizeFirst(ref string input)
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
