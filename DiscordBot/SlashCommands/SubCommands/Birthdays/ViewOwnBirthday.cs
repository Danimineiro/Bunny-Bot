using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class ViewOwnBirthday(DiscordSocketClient client, IBirthdayService birthdays) : IInjectableCommand<ViewOwnBirthday>
{
    private const string LogNameShort = "BirthdayView";
    public static string CommandName => "birthday view";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        ulong guildId = command.GetGuildId();
        SocketGuild socketGuild = client.GetGuild(guildId);
        SocketGuildUser user = socketGuild.GetUser(command.User.Id);

        string description;
        if (birthdays.GetUserBirthday(guildId, user.Id) is GuildUserBirthday birthday)
        {
            description = $"{command.User.Mention}, your birthday is currently set to the *{FormatHelper.ToOrdinal(birthday.Day)} of {FormatHelper.GetMonthName(birthday.Month)}!*";
        }
        else
        {
            description = $"{user.Mention}, your birthday is not set. Set it using the **/birthday add** command!";
        }

        EmbedBuilder embed = new()
        {
            Author = new()
            {
                Name = user.DisplayName,
                IconUrl = user.GetDisplayAvatarUrl()
            },
            Color = await birthdays.GetRandomColor(guildId),
            Title = "Birthday information",
            Description = description,
            Footer = new() { Text = "how are you feeling today? :3" }
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = embed.Build();
        });
    }
}
