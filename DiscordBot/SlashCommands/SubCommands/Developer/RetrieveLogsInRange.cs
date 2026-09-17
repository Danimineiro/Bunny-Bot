using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using System.IO.Compression;

namespace DiscordBot.SlashCommands.SubCommands.Developer;

internal class RetrieveLogsInRange(IDiscordClientLogger logger) : IInjectableCommand<RetrieveLogsInRange, RetrieveLogsInRange.Parms>
{
    private const string LogNameShort = "RetrieveLogs";
    public static string CommandName => "retrieve_logs in_range";

    bool IInjectableCommand.IsGlobalCommand => false;
    async Task IInjectableCommand<RetrieveLogsInRange, Parms>.Run(SocketSlashCommand command, Parms parms)
    {
        await command.DeferAsync(true);

        DateTime startDate = parms.StartDate;
        DateTime endDate = parms.EndDate;

        await RetrieveLogFilesCommon.LoggingSemaphore.WaitAsync();
        try
        {
            string archiveFilePath = $@"{FolderHelper.LogFolder}/{RetrieveLogFilesCommon.FileName}";

            if (File.Exists(archiveFilePath)) File.Delete(archiveFilePath);

            using (ZipArchive zip = ZipFile.Open(archiveFilePath, ZipArchiveMode.Create))
            {
                foreach (string filePath in Directory.EnumerateFiles(FolderHelper.LogFolder, "*.log"))
                {
                    (string fileName, DateTime dayTime) = GetFileNameAndDate(filePath);
                    if (dayTime >= endDate || dayTime < startDate) continue;

                    zip.CreateEntryFromFile(filePath, fileName);
                }
            }
            ;

            await using (FileStream readZipStream = File.OpenRead(archiveFilePath))
            {
                FileAttachment attachment = new(readZipStream, RetrieveLogFilesCommon.FileName);

                await logger.Log($"Retrieved all log files from the {startDate:dd-MM-yy_hh-mm-ss} until {endDate:dd-MM-yy_hh-mm-ss}, initiated user: {command.User.Id}", LogSeverity.Warning, source: LogNameShort);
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

    Parms IInjectableCommand<RetrieveLogsInRange, Parms>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["start_year"] is not long start_year) throw new CommandHandlerException("The start_year could not be parsed");
        if (parms["start_month"] is not long start_month) throw new CommandHandlerException("The start_month could not be parsed");
        if (parms["start_day"] is not long start_day) throw new CommandHandlerException("The start_day could not be parsed");
        if (parms["end_year"] is not long end_year) throw new CommandHandlerException("The end_year could not be parsed");
        if (parms["end_month"] is not long end_month) throw new CommandHandlerException("The end_month could not be parsed");
        if (parms["end_day"] is not long end_day) throw new CommandHandlerException("The end_day could not be parsed");

        return new Parms
        {
            StartYear = Convert.ToInt32(start_year),
            StartMonth = Convert.ToInt32(start_month),
            StartDay = Convert.ToInt32(start_day),
            EndYear = Convert.ToInt32(end_year),
            EndMonth = Convert.ToInt32(end_month),
            EndDay = Convert.ToInt32(end_day)
        };
    }

    internal record Parms()
    {
        public required int StartYear { get; init; }
        public required int StartMonth { get; init; }
        public required int StartDay { get; init; }
        public required int EndYear { get; init; }
        public required int EndMonth { get; init; }
        public required int EndDay { get; init; }

        public DateTime StartDate => new(StartYear, StartMonth, StartDay);
        public DateTime EndDate => new(EndYear, EndMonth, EndDay);
    };
}
