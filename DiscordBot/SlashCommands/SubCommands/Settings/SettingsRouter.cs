using DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;
using DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;

namespace DiscordBot.SlashCommands.SubCommands.Settings;

internal class SettingsRouter : SubCommandRouter, ICommandHandler
{
    public override string LogNameShort { get; } = "SettingsTop";

    protected override string CommandName { get; } = "settings";

    protected override ISubCommand[] SubCommands { get; } =
    [
        new SettingsEditRoleDependencies(),
        new SettingsBirthdayRouter(),
        new SettingsGeneralRouter()
    ];

    private class SettingsBirthdayRouter : SubCommandRouter, ISubCommand
    {
        protected override string CommandName { get; } = "birthdays";

        public override string LogNameShort { get; } = "SettingsBD";

        protected override ISubCommand[] SubCommands { get; } =
        [
            new SetBirthdayChannel(),
            new SetBirthdayRole(),
            new RemoveUserBirthday(),
            new TestEmbed(),
            new SetPostTime(),
            new ForcePostNow(),
            new BirthdaySettingsCommandManager()
        ];
    }

    private class SettingsGeneralRouter : SubCommandRouter, ISubCommand
    {
        protected override string CommandName { get; } = "general";

        public override string LogNameShort { get; } = "SettingsGL";

        protected override ISubCommand[] SubCommands { get; } =
        [
            new TimeoffsetSetting(),
            new ShowTimeSettings(),
            new ToggleLogging(),
            new SetLoggingParms()
        ];
    }
}
