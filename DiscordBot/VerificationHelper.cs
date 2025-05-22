using Discord;
using Discord.WebSocket;
using DiscordBot.SlashCommands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot;
public static class VerificationHelper
{
    private static readonly ChannelType[] SupportedChannelTypes = [ChannelType.Text, ChannelType.PublicThread];

    public static IEmote VerifyAndParseReaction(ref string reaction)
    {
        if (Emote.TryParse(reaction, out Emote emote))
        {
            reaction = emote.ToString();
            return emote;
        }

        if (Emoji.TryParse(reaction, out Emoji emoji))
        {
            reaction = emoji.ToString();
            return emoji;
        }

        throw new CommandHandlerException($"The given reaction \"{reaction}\" couldn't be parsed as either Emoji or Emote.");
    }

    public static void VerifyMessageLink(this SocketGuild guild, string message_link, out ulong channelID, out ulong messageID)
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
        switch (channel.GetChannelType())
        {
            case ChannelType type when SupportedChannelTypes.Contains(type): return;
            case null: throw new NullReferenceException($"Couldn't determine the channel type from the given message link {message_link}");
            default:
                throw new CommandHandlerException($"The channel you are trying to link to the bot is of a type that isn't currently supported.\n" +
                $"Supported channel types are {string.Join(", ", Enum.GetNames<ChannelType>())}.");
        }
    }
}
