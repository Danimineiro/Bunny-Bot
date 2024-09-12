namespace DiscordBot.SlashCommands.SubCommands.Routers;

internal class EmotesRouter : SubCommandRouter
{
    public override string LogNameShort { get; } = "EmotesRtr";

    protected override string TopLevelCommandName { get; } = "emotes";

    protected override ISubCommandHandler[] SubCommands { get; } =
    [
        new AddEmote(),
        new ListEmotes()
    ];
}
