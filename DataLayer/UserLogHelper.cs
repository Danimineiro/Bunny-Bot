using DataLayer.Model;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Text;

namespace DataLayer;

public static class UserLogHelper
{
    public static void CreateUserLogEntry(SocketGuildUser user, string actionTakenDesc)
    {

        StringBuilder messageBodyBuilder = new StringBuilder()
            .Append("**User:** ")
            .AppendLine(user.Mention)
            .Append("**Date:** ")
            .AppendLine(DateTime.UtcNow.ToDiscordString(TimeFormat.ShortDate))
            .Append("**Actions Taken:** ")
            .Append("Automatic removal by ")
            .Append(autoRemoveTypeString)
            .Append(" of member due to rules set using the autoremoval system of bunny bot. Check ")
            .Append(manageCommandMention)
            .AppendLine(" to manage those settings.")
            .Append("**Reason: **")
            .Append("The user was assigned to the ")
            .Append(role.Mention)
            .Append(" role which is set to be removed automatically by this bot.");
    }
}
