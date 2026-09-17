using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using System.IO.Compression;

namespace DiscordBot.SlashCommands.SubCommands.Developer;

internal class RetrieveAllLogs(IDiscordClientLogger logger) : IInjectableCommand<RetrieveAllLogs>
{
    private const string LogNameShort = "RetrieveLogs";
    public static string CommandName => "retrieve_logs all";

    bool IInjectableCommand.IsGlobalCommand => false;
    public async Task Run(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        await RetrieveLogFilesCommon.LoggingSemaphore.WaitAsync();
        try
        {
            string archiveFilePath = $@"{FolderHelper.LogFolder}/{RetrieveLogFilesCommon.FileName}";

            if (File.Exists(archiveFilePath)) File.Delete(archiveFilePath);

            using (ZipArchive zip = ZipFile.Open(archiveFilePath, ZipArchiveMode.Create))
            {
                foreach (string filePath in Directory.EnumerateFiles(FolderHelper.LogFolder, "*.log"))
                {
                    int backSlashIndex = filePath.LastIndexOf('\\');
                    int slashIndex = (backSlashIndex > -0 ? backSlashIndex : filePath.LastIndexOf('/')) + 1;

                    string fileName = filePath[slashIndex..];

                    zip.CreateEntryFromFile(filePath, fileName);
                }
            }
            ;

            await using (FileStream readZipStream = File.OpenRead(archiveFilePath))
            {
                FileAttachment attachment = new(readZipStream, RetrieveLogFilesCommon.FileName);

                await logger.Log($"Retrieved all log files, initiated user: {command.User.Id}", LogSeverity.Warning, source: LogNameShort);
                await command.ModifyOriginalResponseAsync(message =>
                {
                    message.Content = "Here are the requested files:";
                    message.Attachments = new FileAttachment[] { attachment };
                });
            }

            File.Delete(archiveFilePath);
        }
        finally
        {
            RetrieveLogFilesCommon.LoggingSemaphore.Release();
        }
    }
}
