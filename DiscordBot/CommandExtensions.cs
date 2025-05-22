using Discord;
using Discord.WebSocket;
using DiscordBot.SlashCommands;

namespace DiscordBot;

internal static class CommandExtensions
{
    public static Dictionary<string, object> ToDictionary(this IReadOnlyCollection<SocketSlashCommandDataOption> collection) => collection.ToDictionary(option => option.Name, option => option.Value);

    public static ulong GetGuildId(this SocketSlashCommand command)
    {
        if (command.GuildId == null) throw new CommandHandlerException("The server id of the server you are in could not be found");
        return command.GuildId.Value;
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
