using DataLayer.Components;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Images;

internal class AddRandomImage(IRandomImageService randomImages) : IInjectableCommand<AddRandomImage, AddRandomImage.Parms>
{
    private const string LogNameShort = "AddRndImg";
    public static string CommandName => "images add";

    async Task IInjectableCommand<AddRandomImage, Parms>.Run(SocketSlashCommand command, Parms parms)
    {
        await command.DeferAsync();

        if (command.GuildId is not ulong guildId) throw new CommandHandlerException("The id of the server from within you are calling this command could not be found.");

        await randomImages.AddRandomImage(guildId, command.User.Id, parms.AuthorUrl, parms.Author, parms.ImageUrl, parms.Title);

        EmbedBuilder embed = new()
        {
            Title = parms.Title,
            ImageUrl = parms.ImageUrl,
            Author = new()
            {
                Name = parms.Author,
                Url = parms.AuthorUrl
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

    Parms IInjectableCommand<AddRandomImage, Parms>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["title"] is not string title) throw new CommandHandlerException("The title could not be parsed.");
        if (parms["image_url"] is not string image_url) throw new CommandHandlerException("The image_url could not be parsed.");
        if (parms["author"] is not string author) throw new CommandHandlerException("The author could not be parsed.");
        if (parms["author_url"] is not string author_url) throw new CommandHandlerException("The author_url could not be parsed.");

        return new Parms
        {
            Title = title,
            ImageUrl = image_url,
            Author = author,
            AuthorUrl = author_url
        };
    }

    private record Parms
    {
        public required string Title { get; init; }
        public required string ImageUrl { get; init; }
        public required string Author { get; init; }
        public required string AuthorUrl { get; init; }
    }
}
