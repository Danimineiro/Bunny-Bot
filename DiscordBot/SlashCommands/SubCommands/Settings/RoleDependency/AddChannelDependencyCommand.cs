using DataLayer;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DiscordBot.SlashCommands.SubCommands.Settings.RoleDependency;

public class AddChannelDependencyCommand : ISubCommand
{
    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private DiscordDbContext DbContext { get; } = Program.Services.GetRequiredService<DiscordDbContext>();

    public string CommandName => "add_channel_dependency";
    public string LogNameShort => "AddChnlDepend";

    public ServicePresence AssociatedPresence => ServicePresence.None;
    PostCommandAction ICommand.PostCommandAction => PostCommandAction.DoNothing;

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();
        if (parms["channel"] is not IGuildChannel channel) throw new CommandHandlerException("The channel could not be parsed.");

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

        DataLayer.Model.RoleDependency roleDependency = new(channel.Id, RoleDependencyType.Channel)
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
}
