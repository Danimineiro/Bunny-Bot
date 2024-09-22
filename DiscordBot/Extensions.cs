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

    /// <summary>
    ///     Returns a string representing time, formatted to be used in a discord message.
    /// </summary>
    /// <param name="dateTime"></param>
    /// <param name="format">This may only be t, T, d, D, f, F or R. Checkout: https://gist.github.com/LeviSnoot/d9147767abeef2f770e9ddcd91eb85aa</param>
    /// <returns></returns>
    public static string ToDiscordString(this DateTime dateTime, char? format)
    {
        if (format == null) return $"<t:{dateTime.EpochTime()}>";
        return $"<t:{dateTime.EpochTime()}:{format}>";
    }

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
