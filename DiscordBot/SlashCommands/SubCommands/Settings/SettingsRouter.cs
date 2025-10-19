using DiscordBot.SlashCommands.SubCommands.Settings.AuditingSettings;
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
        new SettingsGeneralRouter(),
        new SettingsAuditingRouter()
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

    private class SettingsAuditingRouter : SubCommandRouter, ISubCommand
    {
        protected override string CommandName { get; } = "auditing";

        public override string LogNameShort { get; } = "SettingsAU";
        protected override ISubCommand[] SubCommands { get; } =
        [
            new SetAuditingChannel(),
            new ToggleAuditing()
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
