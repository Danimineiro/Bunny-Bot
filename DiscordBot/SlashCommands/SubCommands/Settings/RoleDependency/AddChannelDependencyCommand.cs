using DataLayer;
using DataLayer.Components.Services.Commands;
using DataLayer.Model.Guilds.RoleManagement.AutoRemoval;
using DataLayer.Utils;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class AddChannelDependencyCommand(DiscordSocketClient DiscordClient, DiscordDbContext DbContext) : IInjectableCommand<AddChannelDependencyCommand, IGuildChannel>
{
    private const string LogNameShort = "AddChnlDepend";
    public static string CommandName => "settings role_dependencies add_channel_dependency";

    public async Task Run(SocketSlashCommand command, IGuildChannel channel)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();

        SocketGuild guild = DiscordClient.GetGuild(channel.GuildId);
        SocketTextChannel socketTextChannel = guild.GetTextChannel(channel.Id);

        bool dependencyExists = await DbContext.RoleDependencies
            .Where(dependency => dependency.DependencyType == RoleDependencyType.Channel && dependency.Guild.Id == guildId)
            .AnyAsync(dependency => dependency.Snowflake == socketTextChannel.Id);

        if (dependencyExists)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"Couldn't add the channel dependency for {socketTextChannel.Mention} because it already exists.";
            });

            return;
        }

        DataLayer.Model.Guilds.RoleManagement.AutoRemoval.RoleDependency roleDependency = new(channel.Id, RoleDependencyType.Channel)
        {
            Guild = await DbContext.DiscordGuilds.FirstAsync(entity => entity.Id == guildId)
        };

        DbContext.RoleDependencies.Add(roleDependency);
        await DbContext.SaveChangesAsync();

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"Added the channel dependency for {socketTextChannel.Mention}. Use ```command\n/settings role_dependencies add_dependency_to_role {roleDependency.Id}``` to specify roles to depend on it.";
        });
    }

    IGuildChannel IInjectableCommand<AddChannelDependencyCommand, IGuildChannel>.ValidateAndUnbox(Dictionary<string, object> parms)
    {
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The channel could not be parsed.");
        return channel;
    }
}
