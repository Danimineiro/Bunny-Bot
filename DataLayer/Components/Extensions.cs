using System.Reflection;

namespace DataLayer.Components;

public static class Extensions
{
    #region Invokation
    public static TType? Invoke<TType>(this MethodInfo method, object? obj, object?[]? parameters) => (TType?)method.Invoke(obj, parameters);

    public static TType? Invoke<TType>(this MethodInfo method) => (TType?)method.Invoke(null, null);

    public static async Task InvokeAsync(this MethodInfo method, object? obj, object?[]? parameters) => await (method.Invoke(obj, parameters) as Task ?? Task.CompletedTask);

    public static async Task InvokeAsync(this MethodInfo method) => await (method.Invoke(null, null) as Task ?? Task.CompletedTask);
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
