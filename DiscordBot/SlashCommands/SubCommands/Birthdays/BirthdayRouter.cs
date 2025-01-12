namespace DiscordBot.SlashCommands.SubCommands.Birthdays;

internal class BirthdayRouter : SubCommandRouter, ICommandHandler
{
    public override string LogNameShort => "Birthday Rtr";

    protected override string CommandName => "birthday";

    protected override ISubCommand[] SubCommands { get; } =
    [
        new AddBirthday(),
        new RemoveBirthday(),
        new ViewOwnBirthday(),
        new ViewOtherBirthday(),
        new NextBirthdays()
    ];
}
