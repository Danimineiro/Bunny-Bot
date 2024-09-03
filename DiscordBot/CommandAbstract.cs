using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot
{
    /// <summary>
    /// Base class for representing a discord slash command.
    /// </summary>
    public abstract class CommandAbstract
    {
        //These two commands might be used to setup select menus, etc.
        /// <summary>
        /// Runs before command is setup.
        /// If this fails, the command will not be setup.
        /// </summary>
        public virtual void PreSetup(DiscordClient client)
        {

        }
        /// <summary>
        /// Runs after command is setup.
        /// </summary>
        public virtual void PostSetup(DiscordClient client) { }


        /// <summary>
        /// Command name
        /// </summary>
        public abstract string Name { get; }
        /// <summary>
        /// Command description
        /// </summary>
        public abstract string Description { get; }
        /// <summary>
        /// Potential ability to build server-specific command configurations? 
        /// Would need a json file for describing them though.
        /// </summary>
        public virtual bool IsGlobal { get { return true; } }

        public virtual SlashCommandOptionBuilder[] Options
        {
            get
            {
                return [];
            }
        }

        public virtual HashSet<InteractionContextType> ContextTypes { get
            {
                return [];
            }
        }

        public virtual GuildPermission? PermissionRequirements { get
            {
                return default;
            } 
        }

        /// <summary>
        /// Handle the executed command.
        /// </summary>
        /// <param name="command"></param>
        /// <returns></returns>
        public virtual async Task HandleCommand(SocketSlashCommand command) {
            await command.RespondAsync("This command is not implimented yet!");
        }
    }

    
}
