namespace DiscordBot;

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
