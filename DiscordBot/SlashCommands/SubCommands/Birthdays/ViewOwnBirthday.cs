using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Birthdays;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class ViewOwnBirthday : ISubCommand
{
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public string CommandName { get; } = "view";
    public string LogNameShort { get; } = "view";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        ulong guildID = command.GetGuildID();
        SocketGuild socketGuild = DiscordClient.GetGuild(guildID);
        SocketGuildUser user = socketGuild.GetUser(command.User.Id);
        ServerData data = ServerDataService.GetGuildData(guildID);
        BirthdayModule birthdayModule = data.BirthdayModule;

        string description;
        if (birthdayModule.TryGetExistingUserBirthday(user.Id, out Birthday? birthday))
        {
            description = $"{command.User.Mention}, your birthday is currently set to the *{FormatHelper.ToOrdinal(birthday.Value.Day)} of {FormatHelper.GetMonthName(birthday.Value.Month)}!*";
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
            Color = birthdayModule.RandomColor,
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
