using DiscordBot.SlashCommands.SubCommands.BirthdayCommands;

namespace DiscordBot.SlashCommands.SubCommands.Birthdays
{
    internal class BirthdayRouter : SubCommandRouter
    {
        public override string LogNameShort => "Birthday Rtr";

        protected override string TopLevelCommandName => "birthday";

        protected override ISubCommandHandler[] SubCommands { get; } =
    [
        new AddBDay()
    ];

    }
}
