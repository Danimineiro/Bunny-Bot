using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace DiscordBot.Roles
{
    public class AddRole : CommandAbstract
    {
        public override string Name => "addreactionrole";

        public override string Description => "Add a reaction role";

        public override SlashCommandOptionBuilder[] Options { get; }= [
                    new SlashCommandOptionBuilder()
                    {
                        Type=ApplicationCommandOptionType.Role,
                        IsRequired=true,
                        Name="reactionrole",
                        Description="Role to add"

                    },
                    new SlashCommandOptionBuilder(){
                        Type=ApplicationCommandOptionType.String,
                        IsRequired=true,
                        Name="emoji",
                        Description="Reaction Emoji to use"
                    },
                    new SlashCommandOptionBuilder(){
                        Type=ApplicationCommandOptionType.String,
                        IsRequired=true,
                        Name="messageid",
                        Description="ID of the message to use"
                    },
                    new SlashCommandOptionBuilder(){
                        Type= ApplicationCommandOptionType.Channel,
                        IsRequired=false,
                        Name="channel",
                        Description="Channel of the message. Defaults to current channel if none."
                    }
                ];


        public override HashSet<InteractionContextType> ContextTypes { get; }= [
                    InteractionContextType.Guild
                    ];
        /*
        public override GuildPermission? PermissionRequirements
        {
            get
            {
                return GuildPermission.ManageChannels | GuildPermission.ManageRoles;
            }
        }
        */
        public override async Task HandleCommand(SocketSlashCommand command)
        {
            if (command.Data.Options.ElementAt(0).Value is not SocketRole role||role==null) return;
            if (command.Data.Options.ElementAt(1).Value is not string emoji||emoji==null) return;
            if (command.Data.Options.ElementAt(2).Value is not string messageID||messageID==null) return;
            ulong channelID = (ulong)command.ChannelId;
            if (command.Data.Options.Count == 4)
            {
                channelID = ((IGuildChannel)command.Data.Options.ElementAt(3).Value).Id;
            }

            ReactionRoleMessage reactionRoleMessage = new ReactionRoleMessage()
            {
                ChannelID = channelID,
                MessageID = ulong.Parse(messageID),
                EmojiRoleDic = new Dictionary<string, string>() { { emoji, role.Name } }
            };
            string formatted = reactionRoleMessage.ToString();
            await command.RespondAsync($"I don't know how to write to json yet, so here's some text instead :3 {formatted}");
            await Logger.Log(formatted,logSeverity: LogSeverity.Info);
        }
    }
}
