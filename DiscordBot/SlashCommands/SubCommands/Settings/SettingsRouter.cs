namespace DiscordBot.SlashCommands.SubCommands.Settings;

internal class SettingsRouter : SubCommandRouter, ICommandHandler
{
    public override string LogNameShort { get; } = "SettingsTop";

    protected override string CommandName { get; } = "settings";

    protected override ISubCommand[] SubCommands { get; } =
    [
        new SettingsBirthdayRouter()
    ];

    private class SettingsBirthdayRouter : SubCommandRouter, ISubCommand
    {
        protected override string CommandName { get; } = "birthday_module";

        public override string LogNameShort { get; } = "SettingsBD";

        protected override ISubCommand[] SubCommands { get; } =
        [
            new SetBirthdayChannel(),
            new RemoveUserBirthday(),
            new EmbedColorSettingsAdd()
        ];
    }
}
