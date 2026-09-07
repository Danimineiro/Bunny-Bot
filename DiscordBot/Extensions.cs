using DataLayer.Components;
using Discord;
using Discord.WebSocket;

namespace DiscordBot;

internal static class Extensions
{
    extension(SocketSlashCommand command)
    {
        public ulong GetGuildId()
        {
            if (command.GuildId == null) throw new CommandHandlerException("The server id of the server you are in could not be found");
            return command.GuildId.Value;
        }
    }

    extension(SocketMessageComponent command)
    {
        public ulong GetGuildId()
        {
            if (command.GuildId == null) throw new CommandHandlerException("The server id of the server you are in could not be found");
            return command.GuildId.Value;
        }
    }

    public static Color NextDiscordColor(this Random random) => new(Convert.ToUInt32(random.Next(Convert.ToInt32(Color.MaxDecimalValue))));

    public static HashSet<int> UniqueRandomNumbers(this Random random, Func<Random, int> randomNumberGenerator, int count, int maximumTries = 65536)
    {
        HashSet<int> result = [];

        int attempts = 0;
        while (result.Count < count && attempts < maximumTries)
        {
            result.Add(randomNumberGenerator(random));
            attempts++;
        }

        return result;
    }
}
