using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.ServiceModules.Birthdays;
using Discord;
using Discord.WebSocket;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace DiscordBot.TimedActions;

internal class BirthdayTasks
{
    [TaskRunner(minutes: 1)]
    public static async Task TryPostBirthdayMessages()
    {
        DateTimeOffset date = DateTimeOffset.UtcNow;
        
        foreach (ulong guildID in ActiveData.LoadedServerIDs)
        {
            try
            {
                await PostBirthdayMessagesForServer(date, guildID);
            }
            catch (Exception ex)
            {
                await Logger.Log("An error occured while trying to post birthday messages for guild with ID: {guildID}", LogSeverity.Error, ex, "Birthdays");
            }
        }
    }

    public static async Task<string?> ForcePostForServer(ulong guildID)
    {
        DateTimeOffset date = DateTimeOffset.UtcNow;
        return await PostBirthdayMessagesForServer(date, guildID, true);
    }

    private static async Task<string?> PostBirthdayMessagesForServer(DateTimeOffset date, ulong guildID, bool force = false)
    {
        ServerData serverData = ActiveData.GetGuildData(guildID);
        BirthdayModule birthdayModule = serverData.BirthdayModule;

        if (!force && !CanPostToday(date, serverData)) return string.Empty;
        if (!birthdayModule.TryGetBirthday(date.Month, date.Day, out Birthday birthday)) return "No birthdays today.";

        await Logger.Log($"Checking for Birthday messages to post in guild {guildID}...", source: "Birthdays");
        if (DiscordClient.Client.SocketClient.GetGuild(guildID) is not SocketGuild socketGuild)
        {
            string missingServerMessage = $"Tried to check for birthdays in the loaded guild with ID {guildID}, but couldn't get it from the SocketClient?";
            await Logger.Log(missingServerMessage, LogSeverity.Warning, source: "Birthdays");
            birthdayModule.LastDayPosted = new(date.Year, date.Month, date.Day);
            await ActiveData.SaveServerData(serverData);
            return missingServerMessage;
        }

        if (birthdayModule.BirthdayChannelID == 0) return "Birthday channel is not set";
        SocketTextChannel socketTextChannel = socketGuild.GetTextChannel(birthdayModule.BirthdayChannelID);
        using IDisposable disposable = socketTextChannel.EnterTypingState();

        await foreach (IReadOnlyCollection<IMessage>? collection in socketTextChannel.GetMessagesAsync(5))
        {
            if (collection == null || force) continue;

            foreach (IMessage message in collection)
            {
                if (!PostedMessagesToday(date, message)) continue;
                
                await Logger.Log($"Already posted Birthdaymessages for Server with ID {guildID} today... Skipping", source: "Birthdays");
                birthdayModule.LastDayPosted = new(date.Year, date.Month, date.Day);
                return string.Empty;
            }
        };

        Embed[] embeds = CreateBirtdayEmbeds(birthdayModule, birthday, socketGuild);

        string successMessage = $"Posted Birthdaymessages for Server with ID {guildID}";
        await socketTextChannel.SendMessageAsync(embeds: embeds);
        await Logger.Log(successMessage, source: "Birthdays");
        birthdayModule.LastDayPosted = new(date.Year, date.Month, date.Day);
        await ActiveData.SaveServerData(serverData);
        return successMessage;
    }

    private static bool CanPostToday(DateTimeOffset date, ServerData serverData)
    {
        BirthdayModule birthdayModule = serverData.BirthdayModule;
        if (date < birthdayModule.GetPostingTimeToday(serverData.SettingsModule.ServerTimeOffset)) return false;
        if (birthdayModule.LastDayPosted >= new DateOnly(date.Year, date.Month, date.Day)) return false;

        return true;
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

    private static bool PostedMessagesToday(DateTimeOffset date, IMessage message)
    {
        DateTimeOffset messageTime = message.CreatedAt.ToOffset(date.Offset);
        return message.Author.Id == DiscordClient.Client.SocketClient.CurrentUser.Id && (messageTime.Month, messageTime.Day) == (date.Month, date.Day);
    }
}
