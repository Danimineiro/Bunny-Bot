using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Components;

public static class Folders
{
    public static string ApplicationDataPath { get; } = $"{Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create)}/{Environment.GetEnvironmentVariable("ApplicationName")}";

    public static string LogFolder { get; } = $"{ApplicationDataPath}/Logs";
}
