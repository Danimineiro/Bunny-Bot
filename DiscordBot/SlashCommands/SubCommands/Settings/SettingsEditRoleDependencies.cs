using DataLayer.Components;
using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Data;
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

    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();
    private IRoleDependencyService RoleDependencyService { get; } = Program.Services.GetRequiredService<IRoleDependencyService>();
    private IReactionEmoteService ReactionEmoteService { get; } = Program.Services.GetRequiredService<IReactionEmoteService>();
    private IDiscordClientLogger Logger { get; } = Program.Services.GetRequiredService<IDiscordClientLogger>();
    private Dictionary<string, InteractionData> InteractionDatas { get; } = [];

    public SettingsEditRoleDependencies()
    {
        DiscordClient.SelectMenuExecuted += DiscordClient_SelectMenuExecuted;
        DiscordClient.ButtonExecuted += DiscordClient_ButtonExecuted;
    }

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.RespondAsync("This command is currently inactive");
        return;

        await command.DeferAsync(true);
        ulong guildId = command.GetGuildId();

        if (!parms.TryGetValue("role", out object? roleObj)) throw new CommandHandlerException("The given role could not be parsed.");
        if (roleObj is not SocketRole role) throw new CommandHandlerException("The given role could not be parsed.");

        await command.ModifyOriginalResponseAsync(async message =>
        {
            message.Content = $"Please select the roles that will depend on {role.Mention}:";
            message.Components = await BuildMessageComponent(role);
        });
    }

    private async Task<MessageComponent> BuildMessageComponent(SocketRole role)
    {
        SocketRole[] dependantRoles = await RoleDependencyService.GetDependantRoles(role);
        SelectMenuDefaultValue[] previouslySelectedRoles = [.. dependantRoles.Select(static dependant => new SelectMenuDefaultValue(dependant.Id, SelectDefaultValueType.Role))];
        InteractionData interactionData = new(role, dependantRoles);
        InteractionDatas[interactionData.InteractionMenuId] = interactionData;

        return new ComponentBuilder()
            .WithSelectMenu(interactionData.InteractionMenuId, minValues: 0, maxValues: 25, type: ComponentType.RoleSelect, defaultValues: previouslySelectedRoles)
            .WithButton("Save Choices.", interactionData.InteractionMenuId + "_Ok", ButtonStyle.Success, ReactionEmoteService.RandomEmote(role.Guild.Id, EmoteType.Hype))
            .WithButton("Cancel Choices.", interactionData.InteractionMenuId + "_Cancel", ButtonStyle.Danger, ReactionEmoteService.RandomEmote(role.Guild.Id, EmoteType.Sad))
            .Build();
    }

    private async Task DiscordClient_SelectMenuExecuted(SocketMessageComponent component)
    {
        if (!InteractionDatas.TryGetValue(component.Data.CustomId, out InteractionData? data)) return;

        await component.DeferAsync(true);
        string responseMessagePostfix = string.Empty;

        try
        {
            data.DependantRoles = component.Data.Roles ?? [];
            if (data.DependantRoles.Any(role => role.Id == data.Role.Id))
            {
                responseMessagePostfix = $"\n-# It is impossible for {data.Role.Mention} to depend on itself. It will thus be ignored.";
            }

            await component.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $"Please select the roles that will depend on {data.Role.Mention}:{responseMessagePostfix}";
            });
        } 
        catch(Exception ex)
        {
            await component.DeleteOriginalResponseAsync();
            await component.FollowupAsync("Something went wrong when trying to process your input. Please contact the delevopers about this error.", ephemeral: true);
            await Logger.LogError(ex, "Something went wrong while trying to evaluate the select menu during editing role dependencies.", LogNameShort);

            InteractionDatas.Remove(data.InteractionMenuId);
        }
    }

    private async Task DiscordClient_ButtonExecuted(SocketMessageComponent component)
    {
        string customId = component.Data.CustomId;
        int seperatorIndex = customId.IndexOf('_');
        if (seperatorIndex == -1) return;

        if (!InteractionDatas.TryGetValue(customId[..seperatorIndex], out InteractionData? data)) return;

        await component.DeferAsync(true);
        if (component.GuildId is not ulong guildId) throw new CommandHandlerException("Could not parse guildId.");

        try
        {
            if (customId.EndsWith("Ok", StringComparison.OrdinalIgnoreCase))
            {
                SocketRole role = data.Role;
                SocketGuild guild = role.Guild;
                
                await RoleDependencyService.ClearRoleDependencies(role);

                StringBuilder messageBuilder = new();
                messageBuilder.AppendLine($"Your changes were successfully saved. {ReactionEmoteService.RandomEmote(guildId, EmoteType.Happy)}");
                messageBuilder.AppendLine($"Roles that depend on {role.Mention} now:");

                if (data.DependantRoles.Count == 0)
                {
                    messageBuilder.AppendLine($"No roles depend on {role.Mention}.");
                }

                foreach(SocketRole dependantRole in data.DependantRoles)
                {
                    if (role.Id == dependantRole.Id) continue;

                    await RoleDependencyService.AddRoleDependency(guild, dependantRole, role);
                    messageBuilder.AppendLine($"- {dependantRole.Mention}");
                }

                await component.FollowupAsync(messageBuilder.ToString(), ephemeral: true);
                return;
            }

            await component.FollowupAsync($"Operation cancelled.", ephemeral: true);
        }
        catch (Exception ex)
        {
            await component.FollowupAsync($"Something went wrong while trying to interpret your input. Operation cancelled. Please notify the devs about this error.", ephemeral: true);
            await Logger.LogError(ex, "Error handling buttons for role dependency settings.", LogNameShort);
        }
        finally
        {
            await component.DeleteOriginalResponseAsync();
            InteractionDatas.Remove(data.InteractionMenuId);
        }
    }

    private record InteractionData(SocketRole Role, IReadOnlyCollection<SocketRole> DependantRoles) 
    {
        public Ulid Id { get; } = Ulid.NewUlid();
        public IReadOnlyCollection<SocketRole> DependantRoles { get; set; } = DependantRoles;
        public string InteractionMenuId => Id.ToString();
    };
}
