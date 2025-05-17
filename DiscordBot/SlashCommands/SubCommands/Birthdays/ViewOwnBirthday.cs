using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class ViewOwnBirthday : ISubCommand
{
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public string CommandName { get; } = "view";
    public string LogNameShort { get; } = "view";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        ulong guildId = command.GetGuildId();
        SocketGuild socketGuild = DiscordClient.GetGuild(guildId);
        SocketGuildUser user = socketGuild.GetUser(command.User.Id);
        GuildData data = ServerDataService.GetGuildData(guildId);

        string description;
        if (BirthdayService.GetUserBirthday(guildId, user.Id) is GuildUserBirthday birthday)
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
            Color = BirthdayService.GetRandomColor(guildId),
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
