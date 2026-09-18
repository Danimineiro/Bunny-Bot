using Discord.WebSocket;
using System.Text;

namespace DataLayer.Utils;

public static class UserLogHelper
{
    public static string CreateUserLogEntryMessage(SocketGuildUser user, Func<StringBuilder, StringBuilder> actionTakenBuilder, Func<StringBuilder, StringBuilder> reasonbuilder)
    {
        StringBuilder builder = new StringBuilder()
            .Append("**User:** ")
            .AppendLine(user.Mention)
            .Append("**Date:** ")
            .AppendLine(DateTime.UtcNow.ToDiscordString(TimeFormat.ShortDate))
            .Append("**Actions Taken:** ");

        actionTakenBuilder(builder).Append("**Reason: **");
        return reasonbuilder(builder).ToString();
    }
}
