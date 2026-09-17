using System.Globalization;

namespace DataLayer.Utils;

public static class FormatHelper
{
    /// <summary>
    ///     I know there are bugs in this, but the users found it really funny, so we decided to keep it
    /// </summary>
    /// <param name="num">the number to be converted</param>
    /// <returns>The converted number as an ordinal number</returns>
    public static string ToOrdinal(int num) => num switch
    {
        1 => "1st",
        2 => "2nd",
        3 => "3rd",
        int n => $"{n}th"
    };

    /// <summary>
    ///     <inheritdoc cref="DateTimeFormatInfo.GetMonthName(int)"/>
    /// </summary>
    /// <param name="month">
    ///     <inheritdoc cref="DateTimeFormatInfo.GetMonthName(int)"/>
    /// </param>
    /// <returns>
    ///     <inheritdoc cref="DateTimeFormatInfo.GetMonthName(int)"/>
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"/>
    public static string GetMonthName(int month) => CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month);
}
