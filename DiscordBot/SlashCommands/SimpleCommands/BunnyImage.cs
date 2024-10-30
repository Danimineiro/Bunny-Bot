using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Emotes;
using DataLayer.Model.ServiceModules.Images;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SimpleCommands;
internal class BunnyImage : ICommandHandler
{
    public string CommandName { get; } = "bunny";

    public string LogNameShort { get; } = "BunnyImage";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    private static readonly char[] slashes = ['\\', '/'];

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();
        ulong guildId = command.GetGuildID();
        ServerData data = ActiveData.GetGuildData(guildId);
        ImageData imageData = data.ImageModule.GetRandomImage();

        if (imageData == default)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"There weren't any bunnies to show you {data.RandomEmote(EmoteType.Sad)}");
            return;
        }

        int urlSlashesIndex = imageData.AuthorUrl.IndexOf("//");
        string faviconUrl = imageData.AuthorUrl[..imageData.AuthorUrl.IndexOfAny(slashes, urlSlashesIndex + 2)] + "/favicon.ico";

        if (faviconUrl == @"https://bsky.app/favicon.ico") 
        {
            faviconUrl = @"https://upload.wikimedia.org/wikipedia/commons/thumb/7/7a/Bluesky_Logo.svg/272px-Bluesky_Logo.svg.png";
        }

        EmbedBuilder builder = new()
        {
            Author = new()
            {
                Name = imageData.Author,
                Url = imageData.AuthorUrl,
                IconUrl = faviconUrl
            },

            ImageUrl = imageData.ImageUrl,
            Title = imageData.Title,
            Color = data.BirthdayModule.RandomColor
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = builder.Build();
        });
    }
}
