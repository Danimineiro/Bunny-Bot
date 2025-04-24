using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.IO.Compression;

namespace DiscordBot.SlashCommands.SubCommands.ZZ_LogFileCommands;

internal class RetrieveAllLogs : ISubCommand
{
    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    private const string FileName = "Logs.zip";

    public string CommandName { get; } = "all";

    public string LogNameShort { get; } = "RetrieveLogs";

    public PostCommandAction PostCommandAction { get; }

    public ServicePresence AssociatedPresence { get; }

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        await ZZ_RetrieveLogFilesRouter.LoggingSemaphore.WaitAsync();
        try
        {
            string archiveFilePath = $@"{Folders.LogFolder}/{FileName}";

            if (File.Exists(archiveFilePath)) File.Delete(archiveFilePath);

            using (ZipArchive zip = ZipFile.Open(archiveFilePath, ZipArchiveMode.Create))
            {
                foreach (string filePath in Directory.EnumerateFiles(Folders.LogFolder, "*.log"))
                {
                    int backSlashIndex = filePath.LastIndexOf('\\');
                    int slashIndex = (backSlashIndex > -0 ? backSlashIndex : filePath.LastIndexOf('/')) + 1;

                    string fileName = filePath[slashIndex..];

                    zip.CreateEntryFromFile(filePath, fileName);
                }
            };

            await using (FileStream readZipStream = File.OpenRead(archiveFilePath))
            {
                FileAttachment attachment = new(readZipStream, FileName);

                await DiscordClientLogger.Log($"Retrieved all log files, initiated user: {command.User.Id}", LogSeverity.Warning, source: LogNameShort);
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
            ZZ_RetrieveLogFilesRouter.LoggingSemaphore.Release();
        }
    }
}
