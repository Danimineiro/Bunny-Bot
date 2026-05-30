using DataLayer.Components;
using Discord.WebSocket;

namespace DiscordBot.SlashCommands.SubCommands.Images;

internal class RemoveImage(IRandomImageService randomImages) : IInjectableCommand<RemoveImage>
{
    private const string LogNameShort = "RmRndImg";
    public static string CommandName => "images remove";

    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (!Ulid.TryParse(parms["ulid"] as string, out Ulid ulid)) throw new CommandHandlerException("Could not parse your input as an Ulid.");

        await randomImages.RemoveRandomImage(ulid);

        await command.ModifyOriginalResponseAsync(message => message.Content = "Successfully removed the image");
    }
}
