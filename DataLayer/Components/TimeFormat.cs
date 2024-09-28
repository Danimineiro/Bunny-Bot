namespace DataLayer.Components;

/// <summary>
///     Used in <see cref="Extensions.ToDiscordString(DateTime, TimeFormat)"/> to change the format of a DateTimeString in Discord.
/// </summary>
public enum TimeFormat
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
