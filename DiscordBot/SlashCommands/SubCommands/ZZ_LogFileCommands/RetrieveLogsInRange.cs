using DataLayer.Components;
using DataLayer.Model.GlobalData.GlobalUsers;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System.IO.Compression;

namespace DiscordBot.SlashCommands.SubCommands.ZZ_LogFileCommands;

internal class RetrieveLogsInRange : ISubCommand
{
    private const string FileName = "Logs.zip";

    public string CommandName { get; } = "in_range";

    public string LogNameShort { get; } = "RetrieveLogs";

    public PostCommandAction PostCommandAction { get; }

    public ServicePresence AssociatedPresence { get; }

    private IDiscordClientLogger DiscordClientLogger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        if (parms["start_year"] is not long start_year) throw new CommandHandlerException("The start_year could not be parsed");
        if (parms["start_month"] is not long start_month) throw new CommandHandlerException("The start_month could not be parsed");
        if (parms["start_day"] is not long start_day) throw new CommandHandlerException("The start_day could not be parsed");
        if (parms["end_year"] is not long end_year) throw new CommandHandlerException("The end_year could not be parsed");
        if (parms["end_month"] is not long end_month) throw new CommandHandlerException("The end_month could not be parsed");
        if (parms["end_day"] is not long end_day) throw new CommandHandlerException("The end_day could not be parsed");

        int startYear = Convert.ToInt32(start_year);
        int startMonth = Convert.ToInt32(start_month);
        int startDay = Convert.ToInt32(start_day);
        int endYear = Convert.ToInt32(end_year);
        int endMonth = Convert.ToInt32(end_month);
        int endDay = Convert.ToInt32(end_day);

        DateTime startDate = new(startYear, startMonth, startDay);
        DateTime endDate = new(endYear, endMonth, endDay);

        await ZZ_RetrieveLogFilesRouter.LoggingSemaphore.WaitAsync();
        try
        {
            string archiveFilePath = $@"{Folders.LogFolder}/{FileName}";

            if (File.Exists(archiveFilePath)) File.Delete(archiveFilePath);

            using (ZipArchive zip = ZipFile.Open(archiveFilePath, ZipArchiveMode.Create))
            {
                foreach (string filePath in Directory.EnumerateFiles(Folders.LogFolder, "*.log"))
                {
                    (string fileName, DateTime dayTime) = GetFileNameAndDate(filePath);
                    if (dayTime >= endDate || dayTime < startDate) continue;

                    zip.CreateEntryFromFile(filePath, fileName);
                }
            };

            await using (FileStream readZipStream = File.OpenRead(archiveFilePath))
            {
                FileAttachment attachment = new(readZipStream, FileName);

                await DiscordClientLogger.Log($"Retrieved all log files from the {startDate:dd-MM-yy_hh-mm-ss} until {endDate:dd-MM-yy_hh-mm-ss}, initiated user: {command.User.Id}", LogSeverity.Warning, source: LogNameShort);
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

    private static (string fileName, DateTime dayTime) GetFileNameAndDate(ReadOnlySpan<char> filePath)
    {
        //$"{Folders.LogFolder}/{InitTime:dd-MM-yy}_{InitTime:hh-mm-ss}.log";
        int backSlashIndex = filePath.LastIndexOf('\\');
        int slashIndex = (backSlashIndex > -0 ? backSlashIndex : filePath.LastIndexOf('/')) + 1;
        ReadOnlySpan<char> fileName = filePath[slashIndex..];

        int dd = int.Parse(fileName[..2]);
        int MM = int.Parse(fileName.Slice(3, 2));
        int yy = int.Parse(fileName.Slice(6, 2)) + 2000;

        int hh = int.Parse(fileName.Slice(9, 2));
        int mm = int.Parse(fileName.Slice(12, 2));
        int ss = int.Parse(fileName.Slice(15, 2));

        return (fileName.ToString(), new(yy, MM, dd, hh, mm, ss));
    }
}
