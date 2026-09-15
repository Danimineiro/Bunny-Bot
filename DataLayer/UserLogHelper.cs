using DataLayer.Model;
using Discord.Rest;
using Discord.WebSocket;
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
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

    public static async Task ScanForumChannelAndCreateGuildUserRestrictionLogEntries(SocketForumChannel forumChannel, DiscordDbContext dbContext)
    {
        foreach (RestThreadChannel channel in await forumChannel.GetActiveThreadsAsync())
        {
            if (!TryParseTopic(channel.Topic, out ReadOnlySpan<char> username, out ulong userId, out DateTimeOffset dateTime))
            {
                // handle
                return;
            }

            
        }
    }

    private static bool TryParseTopic(ReadOnlySpan<char> topic, out ReadOnlySpan<char> userName, [MaybeNullWhen(false)] out ulong userId, [MaybeNullWhen(false)] out DateTimeOffset dateTime)
    {
        int lastDashIndex = topic.LastIndexOf('-');
        ReadOnlySpan<char> dateTimePart = topic[lastDashIndex..].Trim();

        if (!DateTimeOffset.TryParse(dateTimePart, out dateTime))
        {
            userId = default;
            userName = null;
            return false;
        }

        topic = topic[..(lastDashIndex - 1)];
        lastDashIndex = topic.LastIndexOf('-');

        ReadOnlySpan<char> userIdPart = topic[lastDashIndex..].Trim();
        if (!ulong.TryParse(userIdPart, out userId))
        {
            userName = null;
            return false;
        }

        userName = topic[..(lastDashIndex - 1)].Trim();
        return true;
    }
}
