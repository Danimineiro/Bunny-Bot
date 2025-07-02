using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot.SlashCommands.SubCommands.Settings;
internal class SettingsEditRoleDependencies : ISubCommand
{
    public string CommandName { get; } = "edit_role_dependencies";

    public string LogNameShort { get; } = "RoleEdit";

    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;

    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        if (!parms.TryGetValue("role", out object? roleObj)) throw new CommandHandlerException("The given role could not be parsed.");
        if (roleObj is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");

        SelectMenuBuilder builder = new SelectMenuBuilder(type: ComponentType.RoleSelect, customId: "test1");


        await command.ModifyOriginalResponseAsync(message => 
        {
            //message.Components = builder.Build()
        });
    }
}
