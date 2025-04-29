using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using DataLayer.Model.ServiceModules.Emotes;
using DataLayer.Model.ServiceModules.Images;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SimpleCommands;
internal class BunnyImage : ICommandHandler
{
    public string CommandName { get; } = "bunny";

    public string LogNameShort { get; } = "BunnyImage";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    private static readonly char[] slashes = ['\\', '/'];
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();
        ulong guildId = command.GetGuildID();
        ServerData data = ServerDataService.GetGuildData(guildId);
        ImageData imageData = data.ImageModule.GetRandomImage();

        if (imageData == default)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"There weren't any bunnies to show you {data.RandomEmote(EmoteType.Sad)}");
            return;
        }

        int urlSlashesIndex = imageData.AuthorUrl.IndexOf("//") + 2;
        string domain = imageData.AuthorUrl[..imageData.AuthorUrl.IndexOfAny(slashes, urlSlashesIndex)];
        string faviconUrl = $"https://www.google.com/s2/favicons?domain={domain}&sz=128";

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
