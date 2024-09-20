namespace DiscordBot.SlashCommands.SubCommands.Images;

internal class ImagesRouter : SubCommandRouter, ICommandHandler
{
    public override string LogNameShort { get; } = "ImagesRtr";

    protected override string CommandName { get; } = "images";

    protected override ISubCommand[] SubCommands { get; } =
    [
        new AddRandomImage(),
        new RemoveImage()
    ];
}
