using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord.WebSocket;

namespace DiscordBot;

internal static class Extensions
{
    public static SocketTextChannel GetSocketTextChannel(this ReactionRoleMessage message, ulong serverID) => DiscordClient.GetGuild(serverID).GetTextChannel(message.ChannelID);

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
}

internal enum TimeFormat
{
    Default = 0,
    ShortTime = 1 << 0,
    LongTime = 1 << 1,
    ShortDate = 1 << 2,
    LongDate = 1 << 3,
    RelativeTime = 1 << 4,

    ShortDateTime = ShortDate | ShortTime,
    LongDateTime = LongDate | LongTime
}
