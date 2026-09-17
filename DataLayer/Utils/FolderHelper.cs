namespace DataLayer.Utils;

public static class FolderHelper
{
    public static string ApplicationDataPath { get; } = $"{Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create)}/DiscordBot";

    public static string LogFolder { get; } = $"{ApplicationDataPath}/Logs";

    public static string DataPath { get; } = Environment.OSVersion.Platform == PlatformID.Win32NT ? @"..\..\..\..\Data" : @"./Data";
}
