using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalEmotes;
using Discord;
using Discord.WebSocket;
using Newtonsoft.Json.Serialization;

namespace DiscordBot.SlashCommands.SubCommands.Settings;

internal sealed class EmbedColorSettingsAdd : SettingsBase
{
    public override string CommandName { get; } = "embed_add_color";

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (command.GuildId == null) throw new CommandHandlerException("The server id could not be found?");

        int red = Convert.ToInt32(parms["red"]);
        int green = Convert.ToInt32(parms["green"]);
        int blue = Convert.ToInt32(parms["blue"]);

        Color color = new(red, green, blue);

        Ulid id = ActiveData.GetServer(command.GuildId.Value).BirthdayModule.AddEmbedSidebarColor(color);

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
                IconUrl = ActiveData.RandomEmote(EmoteType.Happy).Url,
                Text = "You did it :3"
            },
            Timestamp = DateTimeOffset.Now
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = builder.Build();
        });
        await Logger.Log($"A user added the color {color} to their birthday settings");
    }
}
