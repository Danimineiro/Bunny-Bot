using DiscordBot.SlashCommands.SubCommands.Settings.AuditingSettings;
using DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;
using DiscordBot.SlashCommands.SubCommands.Settings.GeneralSettings;
using DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;
using DiscordBot.SlashCommands.SubCommands.Settings.AutoRemoveSettings;

namespace DiscordBot.SlashCommands.SubCommands.Settings;

internal class SettingsRouter : SubCommandRouter, ICommandHandler
{
    public override string LogNameShort { get; } = "SettingsTop";

    protected override string CommandName { get; } = "settings";

    protected override ISubCommand[] SubCommands { get; } =
    [
        new SettingsBirthdayRouter(),
        new SettingsGeneralRouter(),
        new SettingsAuditingRouter(),
        new SettingsRoleDependencyRouter(),
        new SettingsAutoRemoveRouter()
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

    private class SettingsRoleDependencyRouter : SubCommandRouter, ISubCommand
    {
        protected override string CommandName { get; } = "role_dependencies";

        public override string LogNameShort { get; } = "RoleDepend";

        protected override ISubCommand[] SubCommands { get; } = 
        [
            new AddChannelDependencyCommand(),
            new AddDependencyToRoleCommand(),
            new ListDependenciesCommand(),
            new DeleteDependenciesCommand(),
            new RemoveDependencyFromRoleCommand()
        ];
    }

    private class SettingsAutoRemoveRouter : SubCommandRouter, ISubCommand
    {
        protected override string CommandName { get; } = "auto_remove";

        public override string LogNameShort { get; } = "AutoRemove";

        protected override ISubCommand[] SubCommands { get; } = 
        [
            new EnableAutoRemove(),
            new DisableAutoRemove(),
            new ManageAutoRemove(),
            new StatusAutoRemove(),
            new LoggingAutoRemove()
        ];
    }
}
