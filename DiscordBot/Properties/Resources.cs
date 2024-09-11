using System.Reflection;

namespace DiscordBot.Properties;

internal static class Resources
{
    public static string[] ResourceNames { get; } = Assembly.GetExecutingAssembly().GetManifestResourceNames();
}
