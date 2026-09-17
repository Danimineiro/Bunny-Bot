using DataLayer.Components.Services.Commands;
using Discord;
using Discord.WebSocket;

namespace DiscordBot;

public static class VerificationHelper
{
    private static readonly ChannelType[] SupportedChannelTypes = [ChannelType.Text, ChannelType.PublicThread, ChannelType.News];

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

        throw new UserErrorException($"The given reaction \"{reaction}\" couldn't be parsed as either Emoji or Emote.", "Please check if the Emoji or Emote was inserted correctly.");
    }

    public static async Task<(ulong channelId, ulong messageId)> VerifyMessageLink(this SocketGuild guild, string message_link)
    {
        ulong guildID = guild.Id;

        if (message_link.Split('/', StringSplitOptions.RemoveEmptyEntries) is not ["https:", "discord.com" or "discordapp.com", "channels", string guildID_Str, string channelID_Str, string messageID_Str])
        {
            string exampleLink = $"https://discordapp.com.com/channels/{guildID}/{Random.Shared.NextInt64()}/{Random.Shared.NextInt64()}";
            throw new UserErrorException($"The given message link could not be parsed.", $"Please make sure that it is in a format such as this: <{exampleLink}>.");
        }

        if (!ulong.TryParse(guildID_Str, out ulong guildID_FromMessage)) throw new CommandHandlerException($"The guild ID from your message link \"{guildID_Str}\" couldn't be parsed correctly.");
        if (!ulong.TryParse(channelID_Str, out ulong channelId)) throw new CommandHandlerException($"The channel ID from your message link \"{channelID_Str}\" couldn't be parsed correctly.");
        if (!ulong.TryParse(messageID_Str, out ulong messageId)) throw new CommandHandlerException($"The message ID from your message link \"{messageID_Str}\" couldn't be parsed correctly.");

        if (guildID_FromMessage != guildID) throw new UserErrorException("The message link given is from a different Server and as such couldn't be registered.", "Please use a message link from this server.");

        SocketGuildChannel channel = guild.GetChannel(channelId);
        switch (channel.GetChannelType())
        {
            case ChannelType type when SupportedChannelTypes.Contains(type):
                if (channel is ISocketMessageChannel messageChannel)
                {
                    if (await messageChannel.GetMessageAsync(messageId) is null) throw new UserErrorException($"Couldn't find a message with the given message link {message_link}.", "Please try again or contact the dev team if you believe this to be an error.");
                }

                return (channelId, messageId);

            case null: throw new CommandHandlerException($"Couldn't determine the channel type from the given message link {message_link}");
            default:
                throw new UserErrorException($"The channel you are trying to link to the bot is of a type that isn't currently supported.",
                $"Supported channel types are {string.Join(", ", Enum.GetNames<ChannelType>())}.");
        }
    }
}
