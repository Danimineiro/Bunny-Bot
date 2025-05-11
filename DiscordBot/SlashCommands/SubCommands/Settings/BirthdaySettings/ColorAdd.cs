using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal sealed class ColorAdd : SettingsBase
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IGuildSettingsService GuildSettingsService { get; } = Program.Services.GetRequiredService<IGuildSettingsService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();

    public override string CommandName { get; } = "add_color";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        int red = Convert.ToInt32(parms["red"]);
        int green = Convert.ToInt32(parms["green"]);
        int blue = Convert.ToInt32(parms["blue"]);

        Color color = new(red, green, blue);

        ulong guildId = command.GetGuildId();
        GuildData guildData = ServerDataService.GetGuildData(guildId);
        Ulid id = guildData.BirthdayModule.AddEmbedSidebarColor(color);

        EmbedBuilder builder = new()
        {
            Author = new()
            {
                Name = command.User.GlobalName,
                IconUrl = command.User.GetAvatarUrl()
            },
            Color = color,
            Title = "Color added",
            Description = $"Your color was added successfully with this ID: {id}",
            Footer = new()
            {
                IconUrl = ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy).Url,
                Text = "You did it :3"
            },
            Timestamp = await GuildSettingsService.GetGuildDateTimeOffsetAsync(guildId)
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = builder.Build();
        });
        await DiscordClientLogger.Log($"A user added the color {color} to their birthday settings");
    }
}
