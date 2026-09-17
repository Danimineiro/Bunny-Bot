using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using DataLayer.Model.Guilds.Emotes;
using DataLayer.Model.Guilds.Images;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SimpleCommands;

internal class BunnyImage(IReactionEmoteService reactions, IRandomImageService images) : IInjectableCommand<BunnyImage>
{
    private const string LogNameShort = "BunnyImage";
    public static string CommandName { get; } = "bunny";

    private static readonly char[] slashes = ['\\', '/'];

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync();
        ulong guildId = command.GetGuildId();

        if (await images.GetRandomImage(guildId) is not GuildImage image)
        {
            await command.ModifyOriginalResponseAsync(message => message.Content = $"I'm sorry, but there weren't any bunnies to show you. {reactions.RandomEmote(guildId, EmoteType.Sad)}");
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
