using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Images;

internal class AddRandomImage : ISubCommand
{
    private IRandomImageService RandomImageService { get; } = Program.Services.GetRequiredService<IRandomImageService>();

    public string CommandName { get; } = "add";
    public string LogNameShort { get; } = "AddRndImg";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerAndAddPresence;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.ImageModule;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();

        if (parms["title"] is not string title) throw new CommandHandlerException("The title could not be parsed.");
        if (parms["image_url"] is not string image_url) throw new CommandHandlerException("The image_url could not be parsed.");
        if (parms["author"] is not string author) throw new CommandHandlerException("The author could not be parsed.");
        if (parms["author_url"] is not string author_url) throw new CommandHandlerException("The author_url could not be parsed.");

        if (command.GuildId is not ulong guildId) throw new CommandHandlerException("The id of the server from within you are calling this command could not be found.");

        await RandomImageService.AddRandomImage(guildId, command.User.Id, author_url, author, image_url, title);

        EmbedBuilder embed = new()
        {
            Title = title,
            ImageUrl = image_url,
            Author = new()
            {
                Name = author,
                Url = author_url
            },
            Description = $"Successfully added the image.",
            Color = Random.Shared.NextDiscordColor()
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.None;
            message.Embed = embed.Build();
            message.Content = $"Successfully added the image.";
        });
    }
}
