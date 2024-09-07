using DataLayer.Model.ServiceModules.UserModule;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace ServerDataValidator.Update.UpdateModel
{
    internal readonly record struct OldBirthday
    {
        public string Date { get; init; }

        [JsonIgnore]
        public byte Month => byte.Parse(Date.AsSpan(0, Date.IndexOf('/')));

        [JsonIgnore]
        public byte Day => byte.Parse(Date.AsSpan(Date.IndexOf('/') + 1, Date.Length - (Date.IndexOf('/') + 1)));

        public DiscordUser[] Users { get; init; }
    }
}
