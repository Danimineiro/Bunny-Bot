using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.Birthdays;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.TimedActions;

internal class BirthdayTasks
{
    [TaskRunner(minutes: 1)]
    public static async Task Test()
    {
        DateTimeOffset date = DateTimeOffset.Now;
        
        foreach (ulong guildID in ActiveData.LoadedServerIDs)
        {
            await PostBirthdayMessagesForServer(date, guildID);
        }
    }

    private static async Task PostBirthdayMessagesForServer(DateTimeOffset date, ulong guildID)
    {
        BirthdayModule birthdayModule = ActiveData.GetServer(guildID).BirthdayModule;

        if (!birthdayModule.TryGetBirthday(date.Month, date.Day, out Birthday birthday)) return;

        await Logger.Log($"Checking for Birthday messages to post in guild {guildID}...", source: "Birthdays");
        if (DiscordClient.Client.SocketClient.GetGuild(guildID) is not SocketGuild socketGuild)
        {
            await Logger.Log($"Tried to check for birthdays in the loaded guild with ID {guildID}, but couldn't get it from the SocketClient?", LogSeverity.Warning);
            return;
        }

        SocketTextChannel socketTextChannel = socketGuild.GetTextChannel(birthdayModule.BirthdayChannelID);
        using IDisposable disposable = socketTextChannel.EnterTypingState();


        await foreach (IReadOnlyCollection<IMessage>? collection in socketTextChannel.GetMessagesAsync(5))
        {
            if (collection == null) continue;

            foreach (IMessage message in collection)
            {
                if (IsOwnMessageFromToday(date, message))
                {
                    await Logger.Log($"Already posted Birthdaymessages for Server with ID {guildID} today... Skipping", source: "Birthdays");
                    return;
                }
            }
        };

        Embed[] embeds = CreateBirtdayEmbeds(birthdayModule, birthday, socketGuild);

        await socketTextChannel.SendMessageAsync(embeds: embeds);
    }

    public static Embed[] CreateBirtdayEmbeds(BirthdayModule birthdayModule, Birthday birthday, SocketGuild socketGuild)
    {
        HashSet<ulong> birthdayUsers = birthday.UserIDs;
        SocketGuildUser[] socketGuildUsers = birthdayUsers.Select(user => socketGuild.GetUser(user)).ToArray();

        Embed[] embeds = socketGuildUsers.Select(user =>
        {
            EmbedBuilder embed = new()
            {
                Author = new()
                {
                    Name = user.DisplayName,
                    IconUrl = user.GetDisplayAvatarUrl()
                },
                Color = birthdayModule.RandomColor,
                Title = birthdayModule.RandomTitle,
                Description = string.Format(birthdayModule.RandomDescription, user.Mention),
                Footer = new() { Text = birthdayModule.RandomFooter }
            };

            return embed.Build();
        }).ToArray();
        return embeds;
    }

    private static bool IsOwnMessageFromToday(DateTimeOffset date, IMessage message)
    {
        DateTimeOffset messageTime = message.CreatedAt.ToOffset(date.Offset);
        return message.Author.Id == DiscordClient.Client.SocketClient.CurrentUser.Id && (messageTime.Month, messageTime.Day) == (date.Month, date.Day);
    }
}
