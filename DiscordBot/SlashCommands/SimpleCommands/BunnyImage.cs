using DataLayer.Components;
using DataLayer.Model;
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
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IRandomImageService RandomImageService { get; } = Program.Services.GetRequiredService<IRandomImageService>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();
        ulong guildId = command.GetGuildId();

        GuildData data = ServerDataService.GetGuildData(guildId);
        GuildImage? image = RandomImageService.GetRandomImage(guildId);

        if (image == null)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"I'm sorry, but there weren't any bunnies to show you. {ReactionEmoteService.RandomEmote(guildId, EmoteType.Sad)}");
            return;
        }

        int urlSlashesIndex = image.AuthorUrl.IndexOf("//") + 2;
        string domain = image.AuthorUrl[..image.AuthorUrl.IndexOfAny(slashes, urlSlashesIndex)];
        string faviconUrl = $"https://www.google.com/s2/favicons?domain={domain}&sz=128";

        EmbedBuilder builder = new()
        {
            Author = new()
            {
                Name = image.Author,
                Url = image.AuthorUrl,
                IconUrl = faviconUrl
            },

            ImageUrl = image.ImageUrl,
            Title = image.Title,
            Color = Random.Shared.NextDiscordColor()
        };

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = builder.Build();
        });
    }
}
