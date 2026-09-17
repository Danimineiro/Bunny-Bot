using DataLayer.Components.Services;
using DataLayer.Components.Services.Birthdays;
using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Birthdays;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class ViewOtherBirthday(IDiscordClientLogger logger, IReactionEmoteService reactions, IBirthdayService birthdays) : IInjectableCommand<ViewOtherBirthday, SocketGuildUser>
{
    private const string LogNameShort = "ViewUser";
    public static string CommandName => "birthday view_other";

    async Task IInjectableCommand<ViewOtherBirthday, SocketGuildUser>.Run(SocketSlashCommand command, SocketGuildUser user)
    {
        await logger.Log("A user birthday was viewed by a user.", source: LogNameShort);

        await command.DeferAsync();

        ulong guildId = command.GetGuildId();

        if (birthdays.GetUserBirthday(guildId, user.Id) is not GuildUserBirthday birthday)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.AllowedMentions = new();
                message.Content = $"{user.DisplayName} does not have a birthday date set on this server. {reactions.RandomEmote(guildId, EmoteType.Sad)}";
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
            Color = await birthdays.GetRandomColor(guildId),
            Title = $"{userName}'s birthday information",
            Description = $"{userName} has their birthday set to the {FormatHelper.ToOrdinal(birthday.Day)} of {FormatHelper.GetMonthName(birthday.Month)}."
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = embed.Build();
        });
    }

    SocketGuildUser IInjectableCommand<ViewOtherBirthday, SocketGuildUser>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["user"] is not SocketGuildUser user) throw new CommandHandlerException("Couldn't parse the given user.");
        return user;
    }
}
