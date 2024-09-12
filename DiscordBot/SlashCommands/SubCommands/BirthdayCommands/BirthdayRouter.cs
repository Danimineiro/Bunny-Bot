using DiscordBot.SlashCommands.SubCommands.Routers;

namespace DiscordBot.SlashCommands.SubCommands.BirthdayCommands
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
