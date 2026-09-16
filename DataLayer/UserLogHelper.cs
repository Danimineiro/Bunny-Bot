using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using System.Text;

namespace DataLayer;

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

    public static async Task ScanForumChannelAndCreateGuildUserRestrictionLogEntries(DiscordSocketClient client, SocketForumChannel forumChannel, StringBuilder warnings, StringBuilder success)
    {
        bool notFound = true;

        await foreach (RestThreadChannel channel in forumChannel.GetRestThreadsAsync())
        {
            DateTimeOffset timestamp = channel.CreatedAt;

            if (await TryFindUserId(channel.Name, client) is not IUser user)
            {
                warnings.AppendLine()
                    .AppendLine("**Could not successfully find UserId in Post:**")
                    .Append("Name: `")
                    .Append(channel.Name)
                    .Append('`')
                    .AppendLine()
                    .AppendLine("UserId: `Couldn't parse.`")
                    .Append($"Timestamp: ")
                    .AppendLine(timestamp.ToDiscordString(TimeFormat.ShortDate));

                continue;
            }

            if (notFound) 
            { 
                success.Append("**Successfully found users:** ");
                notFound = false;
            }

            success.AppendLine()
                .Append(user.Username)
                .Append(": ")
                .Append(user.Mention);
        }
    }

    private static async Task<IUser?> TryFindUserId(string topic, DiscordSocketClient client)
    {
        foreach (string split in topic.Split(" - "))
        {
            ReadOnlySpan<char> part = split.Trim();

            if (!ulong.TryParse(part, out ulong localUserId)) continue;
            if (await client.GetUserAsync(localUserId) is not IUser user) continue;

            return user;
        }

        return null;
    }
}
