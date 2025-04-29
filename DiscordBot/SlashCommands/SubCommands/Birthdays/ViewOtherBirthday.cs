using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Birthdays;
using DataLayer.Model.ServiceModules.Emotes;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;
internal class ViewOtherBirthday : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public string CommandName { get; } = "view_other";

    public string LogNameShort { get; } = "ViewUser";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await DiscordClientLogger.Log("A user birthday was viewed by a user.", source: LogNameShort);

        await command.DeferAsync();

        if (parms["user"] is not SocketGuildUser user) throw new CommandHandlerException("Couldn't parse the given user.");

        ulong guildID = command.GetGuildID();
        ServerData guildData = ServerDataService.GetGuildData(guildID);
        BirthdayModule birthdayModule = guildData.BirthdayModule;

        if (!birthdayModule.TryGetExistingUserBirthday(user.Id, out Birthday? birthday))
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.AllowedMentions = new();
                message.Content = $"{user.DisplayName} does not have a birthday date set on this server. {guildData.RandomEmote(EmoteType.Sad)}";
            });

            return;
        }

        string userName = user?.DisplayName ?? "Missing User";
        EmbedBuilder embed = new()
        {
            Author = new()
            {
                Name = userName,
                IconUrl = user?.GetDisplayAvatarUrl() ?? string.Empty
            },
            Color = birthdayModule.RandomColor,
            Title = $"{userName}'s birthday information",
            Description = $"{userName} has their birthday set to the {FormatHelper.ToOrdinal(birthday.Value.Day)} of {FormatHelper.GetMonthName(birthday.Value.Month)}."
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = embed.Build();
        });
    }
}
