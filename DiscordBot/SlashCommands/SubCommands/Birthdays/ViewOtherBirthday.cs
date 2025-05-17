using DataLayer;
using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;
internal class ViewOtherBirthday : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IBirthdayService BirthdayService { get; } = Program.Services.GetRequiredService<IBirthdayService>();

    public string CommandName { get; } = "view_other";

    public string LogNameShort { get; } = "ViewUser";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await DiscordClientLogger.Log("A user birthday was viewed by a user.", source: LogNameShort);

        await command.DeferAsync();

        if (parms["user"] is not SocketGuildUser user) throw new CommandHandlerException("Couldn't parse the given user.");

        ulong guildId = command.GetGuildId();
        GuildData guildData = ServerDataService.GetGuildData(guildId);

        if (BirthdayService.GetUserBirthday(guildId, user.Id) is not GuildUserBirthday birthday)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.AllowedMentions = new();
                message.Content = $"{user.DisplayName} does not have a birthday date set on this server. {ReactionEmoteService.RandomEmote(guildId, EmoteType.Sad)}";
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
            Color = BirthdayService.GetRandomColor(guildId),
            Title = $"{userName}'s birthday information",
            Description = $"{userName} has their birthday set to the {FormatHelper.ToOrdinal(birthday.Day)} of {FormatHelper.GetMonthName(birthday.Month)}."
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = embed.Build();
        });
    }
}
