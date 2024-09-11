namespace DiscordBot.SlashCommands.SubCommands;

internal class EmotesRouter : ISubCommandRouter
{
    protected override string TopLevelCommandName { get; } = "emotes";

    public override string LogNameShort { get; } = "EmotesRouter";

    protected override ISubCommandHandler[] SubCommands { get; } =
    [
        new AddEmote(),
        new ListEmotes()
    ];
}
