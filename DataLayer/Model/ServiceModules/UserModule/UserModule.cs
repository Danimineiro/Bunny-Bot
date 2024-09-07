using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Model.ServiceModules.UserModule
{
    public record UserModule
    {
        public Dictionary<ulong, DiscordUser> DiscordUsers { get; init; } = [];
    }
}
