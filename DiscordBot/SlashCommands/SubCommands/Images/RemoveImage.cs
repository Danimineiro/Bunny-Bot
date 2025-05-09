using DataLayer.Components;
using DataLayer.Model;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Images;

internal class RemoveImage : ISubCommand
{
    private IGuildDataService ServerDataService { get; } = Program.Services.GetRequiredService<IGuildDataService>();
    private IRandomImageService RandomImageService { get; } = Program.Services.GetRequiredService<IRandomImageService>();

    public string CommandName { get; } = "remove";
    public string LogNameShort { get; } = "RmRndImg";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerAndTryRemovePresence;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.ImageModule;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (!Ulid.TryParse(parms["ulid"] as string, out Ulid ulid)) throw new CommandHandlerException("Could not parse your input as an Ulid.");

        GuildData data = ServerDataService.GetGuildData(command.GetGuildId());
        await RandomImageService.RemoveRandomImage(ulid);

        await command.ModifyOriginalResponseAsync(message => message.Content = "Successfully removed the image");
    }
}
