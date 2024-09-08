using DataLayer.Model.ServiceModules;
using DataLayer.Model.ServiceModules.ReactionRoles;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace DiscordBot
{
    internal static class Extensions
    {
        public static SocketTextChannel GetSocketTextChannel(this ReactionRoleMessage message, ulong serverID) => DiscordClient.GetGuild(serverID).GetTextChannel(message.ChannelID);
    }
}
