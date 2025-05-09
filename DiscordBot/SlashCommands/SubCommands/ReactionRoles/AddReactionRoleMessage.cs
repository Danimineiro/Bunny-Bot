using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.Emotes;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.ReactionRoles;

public class AddReactionRoleMessage : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();

    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    public string CommandName { get; } = "add";
    public string LogNameShort { get; } = "ReactRoleAdd";

    public ServicePresence AssociatedPresence { get; } = ServicePresence.ReactionModule;

    PostCommandAction ICommand.PostCommandAction { get; } = PostCommandAction.SaveServerAndAddPresence;

    public static readonly ChannelType[] SupportedChannelTypes = [ ChannelType.Text, ChannelType.PublicThread ];

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();
        SocketGuild guild = DiscordClient.GetGuild(guildId);

        if (parms["reaction_role"] is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");
        if (parms["reaction_emoji"] is not string reaction) throw new CommandHandlerException("The given reaction could not be parsed.");
        if (parms["message_link"] is not string message_link) throw new CommandHandlerException("The given message link could not be parsed.");

        VerifyMessageLink(guild, message_link, out ulong channelID, out ulong messageID);
        VerifyAndParseReaction(ref reaction);

        if (guild.GetRole(role.Id) == null) throw new CommandHandlerException($"Please check that the given role is assignable. The role was {role.Name}");

        ReactionRoleCreationArgs args = new()
        {
            ChannelID = channelID,
            MessageID = messageID,
            Emoji = reaction,
            RoleID = role.Id
        };

        GuildData data = ServerDataService.GetGuildData(guildId);
        try
        {
            if (!data.ReactionRoleModule.Add(args, out string reason)) throw new CommandHandlerException(reason);
            if (!data.ReactionRoleModule.ReactionRoleMessages.TryGetValue(args.ReactionRoleMessageID, out ReactionRoleMessage msg)) throw new CommandHandlerException("Couldn't find message in DB right after adding it?");

            await msg.CreateReaction(guild, reaction, DiscordClientLogger);
        }
        catch (HttpException ex)
        {
            if (ex.DiscordCode == DiscordErrorCode.UnknownEmoji) throw new CommandHandlerException("**Couldn't fulfill the request:**\nOne or more of the provided emoji couldn't be found. \n-# Please check that the emoji you provided are emoji from your server.");
            return;
        }

        await DiscordClientLogger.Log($"Successfully added a new reactionRoleMessage to the server with ID: {guildId}", source: LogNameShort);
        await command.ModifyOriginalResponseAsync(message => message.Content = $"{ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy)} Successfully added a new reaction role to your [message]({message_link})!");
    }

    private static void VerifyAndParseReaction(ref string reaction)
    {
        if (Emote.TryParse(reaction, out Emote emote))
        {
            reaction = emote.ToString();
            return;
        }

        if (Emoji.TryParse(reaction, out Emoji emoji))
        {
            reaction = emoji.ToString();
            return;
        }

        throw new CommandHandlerException($"The given reaction \"{reaction}\" couldn't be parsed as either Emoji or Emote.");
    }

    private static void VerifyMessageLink(SocketGuild guild, string message_link, out ulong channelID, out ulong messageID)
    {
        ulong guildID = guild.Id;

        if (message_link.Split('/', StringSplitOptions.RemoveEmptyEntries) is not ["https:", "discord.com", "channels", string guildID_Str, string channelID_Str, string messageID_Str])
        {
            string exampleLink = $"https://discord.com/channels/{guildID}/{Random.Shared.NextInt64()}/{Random.Shared.NextInt64()}";
            throw new CommandHandlerException($"The given message link could not be parsed. Please make sure that it is in a format such as this: {exampleLink}");
        }

        if (!ulong.TryParse(guildID_Str, out ulong guildID_FromMessage)) throw new CommandHandlerException($"The guild ID from your message link \"{guildID_Str}\" couldn't be parsed correctly.");
        if (!ulong.TryParse(channelID_Str, out channelID)) throw new CommandHandlerException($"The channel ID from your message link \"{channelID_Str}\" couldn't be parsed correctly.");
        if (!ulong.TryParse(messageID_Str, out messageID)) throw new CommandHandlerException($"The message ID from your message link \"{messageID_Str}\" couldn't be parsed correctly.");

        if (guildID_FromMessage != guildID) throw new CommandHandlerException("The message link given is from a different Server and as such couldn't be registered. Please use a message link from this server.");

        SocketGuildChannel channel = guild.GetChannel(channelID);
        switch(channel.GetChannelType())
        {
            case ChannelType type when SupportedChannelTypes.Contains(type): return;
            case null: throw new NullReferenceException($"Couldn't determine the channel type from the given message link {message_link}");
            default: throw new CommandHandlerException($"The channel you are trying to link to the bot is of a type that isn't currently supported.\n" +
                $"Supported channel types are {string.Join(", ", Enum.GetNames<ChannelType>())}.");
        };
    }
}
