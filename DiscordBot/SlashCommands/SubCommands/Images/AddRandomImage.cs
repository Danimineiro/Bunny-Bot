using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Images;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Images;

internal class AddRandomImage : ISubCommand
{
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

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

        if (command.GuildId is not ulong guildID) throw new CommandHandlerException("The id of the server from within you are calling this command could not be found.");

        ImageData imageData = new()
        {
            Title = title,
            ImageUrl = image_url,
            Author = author,
            AuthorUrl = author_url,
            UserID = command.User.Id
        };

        ServerDataService.GetGuildData(guildID).ImageModule.RandomImages.Add(imageData);
        
        EmbedBuilder embed = new()
        {
            Title = title,
            ImageUrl = image_url,
            Author = new()
            {
                Name = author,
                Url = author_url
            },
            Description = $"Registered the image to the bot with ULID: {imageData.Ulid} and UserID: {command.User.Id}.",
            Color = Random.Shared.NextDiscordColor()
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Flags = MessageFlags.None;
            message.Embed = embed.Build();
            message.Content = $"Registered the image to the bot with ULID: {imageData.Ulid} and UserID: {command.User.Id}.";
        });
    }
}
