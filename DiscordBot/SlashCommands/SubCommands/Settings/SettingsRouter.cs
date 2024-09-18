using DiscordBot.SlashCommands.SubCommands.Settings.BirthdayEmbed;
using DiscordBot.SlashCommands.SubCommands.Settings.BirthdaySettings;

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
        protected override string CommandName { get; } = "birthdays";

        public override string LogNameShort { get; } = "SettingsBD";

        protected override ISubCommand[] SubCommands { get; } =
        [
            new SetBirthdayChannel(),
            new RemoveUserBirthday(),
            new ColorAdd(),
            new ColorsList(),
            new ColorRemove(),
            new TitleAdd(),
            new TitlesList(),
            new TitleRemove(),
            new DescriptionAdd(),
            new DescriptionsList(),
            new DescriptionRemove(),
            new FooterAdd(),
            new FootersList(),
            new FooterRemove(),
            new TestEmbed()
        ];
    }
}
