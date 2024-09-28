namespace DiscordBot.SlashCommands.SubCommands.ZZ_LogFileCommands;

internal sealed class ZZ_RetrieveLogFilesRouter : SubCommandRouter, ICommandHandler
{
    protected override string CommandName { get; } = "retrieve_logs";

    public override string LogNameShort { get; } = "LogGetter";

    public static SemaphoreSlim LoggingSemaphore { get; } = new(1, 1);

    protected override ISubCommand[] SubCommands { get; } =
    [
        new RetrieveAllLogs(),
        new RetrieveLogsInRange()
    ];
}
