using Discord.WebSocket;
using DiscordBot.SlashCommands;
using System.Reflection;

namespace DiscordBot;

internal static class Extensions
{
    #region Invokation
    public static TType? Invoke<TType>(this MethodInfo method, object? obj, object?[]? parameters) => (TType?)method.Invoke(obj, parameters);

    public static TType? Invoke<TType>(this MethodInfo method) => (TType?)method.Invoke(null, null);

    public static async Task InvokeAsync(this MethodInfo method, object? obj, object?[]? parameters) => await (method.Invoke(obj, parameters) as Task ?? Task.CompletedTask);

    public static async Task InvokeAsync(this MethodInfo method) => await (method.Invoke(null, null) as Task ?? Task.CompletedTask);
    #endregion

    #region CommandHelper
    public static Dictionary<string, object> ToDictionary(this IReadOnlyCollection<SocketSlashCommandDataOption> collection) => collection.ToDictionary(option => option.Name, option => option.Value);

    public static ulong GetGuildID(this SocketSlashCommand command)
    {
        if (command.GuildId == null) throw new CommandHandlerException("The server id of the server you are in could not be found");
        return command.GuildId.Value;
    }

    public static Discord.Color NextDiscordColor(this Random random) => new(Convert.ToUInt32(random.Next(Convert.ToInt32(Discord.Color.MaxDecimalValue))));
    #endregion

    #region TimeFormat
    public static int EpochTime(this DateTime dateTime) => Convert.ToInt32((dateTime - DateTime.UnixEpoch).TotalSeconds);

    public static string ToDiscordString(this DateTimeOffset dateTimeOffset, TimeFormat format = TimeFormat.Default) => dateTimeOffset.DateTime.ToDiscordString(format);

    public static string ToDiscordString(this DateTime dateTime, TimeFormat format = TimeFormat.Default)
    {
        return $"<t:{dateTime.EpochTime()}{format switch
        {
            TimeFormat.ShortTime => ":t",
            TimeFormat.LongTime => ":T",
            TimeFormat.ShortDate => ":d",
            TimeFormat.LongDate => ":D",
            TimeFormat.ShortDateTime => ":f",
            TimeFormat.LongDateTime => ":F",
            TimeFormat.RelativeTime => ":R",
            _ => string.Empty
        }}>";
    }
    #endregion
}
