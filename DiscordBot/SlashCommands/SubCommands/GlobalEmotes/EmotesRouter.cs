namespace DiscordBot.SlashCommands.SubCommands.GlobalEmotes;

internal class EmotesRouter : SubCommandRouter, ICommandHandler
{
    public override string LogNameShort { get; } = "EmotesRtr";

    protected override string CommandName { get; } = "emotes";

    protected override ISubCommand[] SubCommands { get; } =
    [
        new AddEmote(),
        new ListEmotes()
    ];
}
