namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class BirthdayRouter : SubCommandRouter, ICommandHandler
{
    public override string LogNameShort => "Birthday Rtr";

    protected override string CommandName => "birthday";

    protected override ISubCommand[] SubCommands { get; } =
    [
        new AddBDay(),
        new RemoveBDay()
    ];

}
