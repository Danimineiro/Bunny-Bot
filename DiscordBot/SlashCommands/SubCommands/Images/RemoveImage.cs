using DataLayer.Components;
using DataLayer.Model;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Images;

internal class RemoveImage : ISubCommand
{
    private IServerDataService ServerDataService { get; } = Program.Services.GetRequiredService<IServerDataService>();

    public string CommandName { get; } = "remove";
    public string LogNameShort { get; } = "RmRndImg";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.SaveServerAndTryRemovePresence;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.ImageModule;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (!Ulid.TryParse(parms["ulid"] as string, out Ulid ulid)) throw new CommandHandlerException("Could not parse your input as an Ulid.");

        ServerData data = ServerDataService.GetGuildData(command.GetGuildID());
        if (!data.ImageModule.RemoveRandomImage(ulid)) throw new CommandHandlerException($"Couldn't find an image with an ulid of {ulid}");

        await command.ModifyOriginalResponseAsync(message => message.Content = "Successfully removed the image");
    }
}
