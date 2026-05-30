namespace DiscordBot.SlashCommands.SubCommands.Developer;

internal sealed class RetrieveLogFilesCommon 
{
    public const string FileName = "Logs.zip";
    public static SemaphoreSlim LoggingSemaphore { get; } = new(1, 1);
}
