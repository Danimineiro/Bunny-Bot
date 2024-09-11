namespace DiscordBot.SlashCommands.SubCommands;

internal interface ISubCommandHandler : ICommand
{
    string SubCommandName { get; }

    string ICommand.CommandName => SubCommandName;
}
