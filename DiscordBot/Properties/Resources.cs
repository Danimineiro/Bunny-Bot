using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.Properties
{
    internal static class Resources
    {
        public static string[] ResourceNames { get; } = Assembly.GetExecutingAssembly().GetManifestResourceNames();
    }
}
