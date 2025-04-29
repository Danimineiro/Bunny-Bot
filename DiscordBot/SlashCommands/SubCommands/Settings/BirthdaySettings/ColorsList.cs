using DataLayer.Components;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Collections.Concurrent;
using System.Numerics;
using System.Text;

namespace DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

internal class ColorsList : SettingsBase
{
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public override string CommandName { get; } = "list_colors";

    public override PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public override async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (command.GuildId == null) throw new CommandHandlerException("We couldn't determine the server ID of the server you are in");
        ConcurrentDictionary<Ulid, Discord.Color> embedSidebarColors = ServerDataService.GetGuildData(command.GuildId.Value).BirthdayModule.EmbedSidebarColors;

        const int multiplicator = 25;
        int width = multiplicator * 10;
        int height = multiplicator * embedSidebarColors.Count;

        SixLabors.ImageSharp.Image image = new Image<Bgr24>(width, height);

        int index = 0;
        StringBuilder messageBuilder = new("### Colors in order:\n```");
        foreach ((Ulid id, Discord.Color color) in embedSidebarColors)
        {
            image.Mutate(x =>
            {
                PointF[] points =
                [
                    new PointF(0f, multiplicator * index), //shift height by 25f every iteration
                    new PointF(multiplicator * 10, multiplicator * index),
                    new PointF(multiplicator * 10, multiplicator * (index + 1)),
                    new PointF(0f, multiplicator * (index + 1)),
                ];

                Vector4 vector = new(color.R / 255f, color.G / 255f, color.B / 255f, 255f);
                x.FillPolygon(new SixLabors.ImageSharp.Color(vector), points);

                index++;
            });

            messageBuilder.AppendLine($"ID: {id}, color: {color}, (R: {color.R:000}, G: {color.G:000}, B: {color.B:000})");
        }
        messageBuilder.Append("```");

        await using MemoryStream stream = new();
        await image.SaveAsync(stream, new PngEncoder());
        stream.Position = 0;

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = messageBuilder.ToString();
            message.Attachments = new FileAttachment[] { new(stream, "colors.png") };
        });
    }
}
