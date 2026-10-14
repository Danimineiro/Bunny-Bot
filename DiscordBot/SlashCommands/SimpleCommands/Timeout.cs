using DataLayer;
using DataLayer.Components;
using DataLayer.Components.Services.Commands;
using DataLayer.Model;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.ObjectPool;
using System.Text;

namespace DiscordBot.SlashCommands.SimpleCommands;

internal class Timeout(DiscordSocketClient client, ObjectPool<StringBuilder> stringBuilderPool) : IInjectableCommand<Timeout, Timeout.TimeoutParms>
{
    public static string CommandName => "timeout";

    async Task IInjectableCommand<Timeout, TimeoutParms>.Run(SocketSlashCommand command, TimeoutParms parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();
        SocketGuild guild = client.GetGuild(guildId);

        if (!guild.CurrentUser.GuildPermissions.ModerateMembers) throw new UserErrorException("The bot cannot timout a user, as it is missing the time out members permission.", "Please add the missing permission.");

        (SocketGuildUser targetUser, TimeSpan timeSpan, string? reason) = parms;
        SocketGuildUser initiatingUser = guild.GetUser(command.User.Id);

        if (initiatingUser.Roles.MaxBy(static role => role.Position) is not SocketRole highestInitiatorRole) throw new UserErrorException("You don't have any roles and should not be able to run this command.");
        SocketRole? highestTargetRole = targetUser.Roles.MaxBy(static role => role.Position);
        SocketRole? highestbotRole = guild.CurrentUser.Roles.MaxBy(static role => role.Position);

        if (initiatingUser == targetUser) throw new UserErrorException("You can not timeout yourself.");
        if (targetUser == guild.CurrentUser) throw new UserErrorException("The bot can not timeout itself.");

        int highestTargetRolePosition = highestTargetRole?.Position ?? 0;
        if (highestTargetRolePosition > highestInitiatorRole.Position) throw new UserErrorException("You can not timeout a user with a role ranked higher than your own.");
        if (highestTargetRolePosition > (highestbotRole?.Position ?? 0)) throw new UserErrorException("The bot can not timeout a user with a role ranked higher than its own.");

        StringBuilder auditLogEntry = stringBuilderPool.Get();

        try
        {
            auditLogEntry.Append("Time out initiated by ")
                .Append(initiatingUser.Username)
                .Append('.');

            if (!string.IsNullOrWhiteSpace(reason))
            {
                auditLogEntry.Append(" With Reason: \"")
                    .Append(reason)
                    .Append("\".");
            }

            await targetUser.SetTimeOutAsync(timeSpan, new RequestOptions() { AuditLogReason = auditLogEntry.ToString() });

            DateTimeOffset targetTime = DateTimeOffset.UtcNow + timeSpan;
            ComponentBuilderV2 builder = InteractionHelper.CreateSuccessMessageComponentBuilder($"Successfully timed out {targetUser.Mention} until {targetTime.ToDiscordString(TimeFormat.ShortDateTime)}.");
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Flags = MessageFlags.ComponentsV2 | MessageFlags.Ephemeral;
                message.Components = builder.Build();
            });
        }
        finally
        {
            stringBuilderPool.Return(auditLogEntry);
        }
    }

    public TimeoutParms ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["user"] is not SocketGuildUser user) throw new CommandHandlerException("Couldn't parse the given user.");
        if (parms["duration"] is not long durationLong) throw new CommandHandlerException("Couldn't parse the given duration.");
        if (parms["unit"] is not string unitStr) throw new CommandHandlerException("Couldn't parse the given unit into a string.");
        if (Enum.TryParse(unitStr, out TimeoutUnit unit)) throw new CommandHandlerException("Couldn't parse the given unit into the valid enum values.");

        if (durationLong > int.MaxValue) throw new UserErrorException($"The duration can not exceed the integer limit of {int.MaxValue}.");
        int duration = Convert.ToInt32(durationLong);

        TimeSpan span = unit switch
        {
            TimeoutUnit.Seconds => new(0, 0, duration),
            TimeoutUnit.Minutes => new(0, duration, 0),
            TimeoutUnit.Hours => new(duration, 0, 0),
            TimeoutUnit.Days => new(duration, 0, 0, 0),
            _ => throw new CommandHandlerException("Couldn't parse the given unit into a valid time span."),
        };

        if (span.TotalDays > 28) throw new UserErrorException("The given timespan exceeds the limit set by Discord. You may only timeout a user for a duration of less than 28 days.");

        parms.TryGetValue("reason", out object? reasonStr);
        return new(user, span, reasonStr as string);
    }

    internal readonly record struct TimeoutParms(SocketGuildUser User, TimeSpan TimeSpan, string? Reason);

    internal enum TimeoutUnit
    {
        Seconds,
        Minutes,
        Hours,
        Days
    }
}
