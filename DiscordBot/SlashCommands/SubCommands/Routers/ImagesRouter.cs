namespace DiscordBot.SlashCommands.SubCommands.Routers;

internal class ImagesRouter : SubCommandRouter
{
    public override string LogNameShort { get; } = "ImagesRtr";

    protected override string TopLevelCommandName { get; } = "images";

    protected override ISubCommandHandler[] SubCommands { get; } =
    [
        new AddRandomImage()
    ];
}
