using DataLayer.Components.Services.Commands;
using DataLayer.Components.Services.Guild;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Images;

internal class RemoveImage(IRandomImageService randomImages) : IInjectableCommand<RemoveImage>
{
    private const string LogNameShort = "RmRndImg";
    public static string CommandName => "images remove";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (!Ulid.TryParse(parms["ulid"] as string, out Ulid ulid)) throw new UserErrorException($"Could not parse your input of \"{parms["ulid"]}\" as an Ulid.", "Please check if the Id you supplied was complete.");

        await randomImages.RemoveRandomImage(ulid);

        await command.ModifyOriginalResponseAsync(message => message.Content = "Successfully removed the image");
    }
}
