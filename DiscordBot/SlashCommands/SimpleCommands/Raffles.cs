using DataLayer.Model;
using Discord;
using Discord.Rest;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualBasic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace DiscordBot.SlashCommands.SimpleCommands;
internal class Raffles : ICommandHandler
{
    public PostCommandAction PostCommandAction { get; } = PostCommandAction.DoNothing;
    public ServicePresence AssociatedPresence { get; } = ServicePresence.None;
    public string LogNameShort { get; } = "Raffles";
    public string CommandName { get; } = "raffle";

    private DiscordSocketClient DiscordClient { get; } = Program.Services.GetRequiredService<DiscordSocketClient>();

    private Dictionary<Ulid, InteractionContext> InteractionContexts { get; } = [];

    public Raffles()
    {
        DiscordClient.SelectMenuExecuted += DiscordClient_SelectMenuExecuted;
        DiscordClient.ButtonExecuted += DiscordClient_ButtonExecuted;
    }

    public async Task HandleCommand(SocketSlashCommand command, Dictionary<string, object> parms)
    {
        await command.DeferAsync(true);

        ulong guildId = command.GetGuildId();
        SocketGuild guild = DiscordClient.GetGuild(guildId);

        if (parms["message_link"] is not string message_link) throw new CommandHandlerException("The given message link could not be parsed.");
        if (parms["reaction_emoji"] is not string emoteString) throw new CommandHandlerException("The given reaction could not be parsed.");
        if (parms["result_post_channel"] is not SocketTextChannel postingChannel) throw new CommandHandlerException("The channel could not be parsed.");

        int drawAmount = 1;
        if (parms.TryGetValue("draw_amount", out object? drawAmountObj))
        {
            drawAmount = Convert.ToInt32(drawAmountObj);
        }

        Ulid interactionId = Ulid.NewUlid();

        guild.VerifyMessageLink(message_link, out ulong channelId, out ulong messageId);
        IEmote emote = VerificationHelper.VerifyAndParseReaction(ref emoteString);

        if (await guild.GetTextChannel(channelId).GetMessageAsync(messageId) is not RestMessage message) throw new CommandHandlerException("The given message could not be loaded. Please attempt the command again, or report the error to the bot maker if the issue persists.");

        if (!message.Reactions.TryGetValue(emote, out ReactionMetadata reactionMetadata))
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $":x: Couldn't find any reactions using {emote}.";
            });

            return;
        }

        List<SocketGuildUser> participants = new(reactionMetadata.ReactionCount);
        await foreach (IReadOnlyCollection<IUser>? users in message.GetReactionUsersAsync(emote, 100, type: ReactionType.Normal))
        {
            if (users is null) return;
            participants.AddRange(users.Where(user => !user.IsBot).Select(user => guild.GetUser(user.Id)).Where(user => user is not null));
        }

        if (participants.Count == 0)
        {
            await command.ModifyOriginalResponseAsync(message =>
            {
                message.Content = $":x: Couldn't find any non-bot users that reacted using {emote}.";
            });

            return;
        }

        SocketGuildUser[] winners = GetWinners(drawAmount, participants);
        InteractionContexts.Add(interactionId, new(interactionId, winners, participants, emote, postingChannel));

        await command.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = MakeEmbed(winners);
            message.Content = "Reroll a user or push message?";
            message.Components = MakeMessageComponents(winners, interactionId);
        });
    }

    private static SocketGuildUser[] GetWinners(int drawAmount, List<SocketGuildUser> participants)
    {
        HashSet<int> winningUserIndexes = Random.Shared.UniqueRandomNumbers(random => random.Next(participants.Count), drawAmount);
        SocketGuildUser[] winners = [.. winningUserIndexes.Select(index => participants[index])];
        return winners;
    }

    private static Embed MakeEmbed(SocketGuildUser[] winners)
    {
        IEnumerable<string> valueFields = MakeEmbedValueFields(winners);

        return new EmbedBuilder()
        {
            Title = "Raffle results",
            Fields = [..valueFields.Select(valueField => new EmbedFieldBuilder() { Name = "Current Winners:", Value = valueField })]
        }.Build();
    }

    private static IEnumerable<string> MakeEmbedValueFields(SocketGuildUser[] winners)
    {
        StringBuilder current = new(winners[0].Mention);
        for (int index = 1; index < winners.Length; index++)
        {
            string nextAppend = $", {winners[index].Mention}";

            if (current.Length + nextAppend.Length <= 1024)
            {
                current.Append(nextAppend);
                continue;
            }

            yield return current.ToString();
            current = new(winners[index].Mention);
        }

        yield return current.ToString();
    }

    private static IEnumerable<SelectMenuBuilder> MakeBuilders(SocketGuildUser[] winners, Ulid interactionId)
    {
        IEnumerable<SelectMenuOptionBuilder> userSelectOptions = winners.Select(user =>
        {
            return new SelectMenuOptionBuilder()
            {
                Description = $"Replace {user.DisplayName} ({user.GlobalName}) with another user.",
                Label = user.DisplayName,
                Value = user.Id.ToString()
            };
        });

        int interactionCount = 0;
        List<SelectMenuOptionBuilder> options = new(SelectMenuBuilder.MaxOptionCount);

        foreach (SelectMenuOptionBuilder item in userSelectOptions)
        {
            options.Add(item);

            if (options.Count < SelectMenuBuilder.MaxOptionCount - 1) continue;

            yield return new($"{interactionId}_{interactionCount}", options, "Select users to reroll", options.Count, 1);
            interactionCount++;

            options = new(SelectMenuBuilder.MaxOptionCount);
        }

        yield return new($"{interactionId}_{interactionCount}", options, "Select users to reroll", options.Count, 1);
    }

    private async Task DiscordClient_ButtonExecuted(SocketMessageComponent component)
    {
        if (!TryGetInteractionContext(component, out InteractionContext? context)) return;

        await component.DeferAsync();

        SocketTextChannel postingChannel = context.PostingChannel;
        using IDisposable typingState = postingChannel.EnterTypingState();

        await postingChannel.SendMessageAsync($"Congratulations to {string.Join(", ", context.Winners.Select(user => user.Mention))}. :tada: :tada: :tada:", allowedMentions: new(AllowedMentionTypes.Users));

        await component.ModifyOriginalResponseAsync(message =>
        {
            message.Content = "Winning message posted.";
            message.Embed = null;
            message.Components = null;
        });

        InteractionContexts.Remove(context.InteractionId);
    }

    private async Task DiscordClient_SelectMenuExecuted(SocketMessageComponent component)
    {
        if (!TryGetInteractionContext(component, out InteractionContext? context)) return;

        await component.DeferAsync();

        if (component.GuildId is not ulong guldId)
        {
            await component.ModifyOriginalResponseAsync(message =>
            {
                message.Content = ":x: Couldn't determine the guild id anymore. Command canceled.";
                message.Embed = null;
                message.Components = null;
            });

            InteractionContexts.Remove(context.InteractionId);
            return;
        }

        SocketGuild socketGuild = DiscordClient.GetGuild(guldId);
        List<SocketGuildUser> participants = context.Participants;

        foreach (string? value in component.Data.Values)
        {
            if (!ulong.TryParse(value, out ulong userId)) continue;
            participants.Remove(socketGuild.GetUser(userId));
        }

        if (participants.Count == 0)
        {
            await component.ModifyOriginalResponseAsync(message =>
            {
                message.Content = ":x: After removing the selected users, there were no more users left to raffle with.";
                message.Embed = null;
                message.Components = null;
            });

            InteractionContexts.Remove(context.InteractionId);
            return;
        }

        SocketGuildUser[] winners = GetWinners(context.Winners.Length, participants);

        await component.ModifyOriginalResponseAsync(message =>
        {
            message.Embed = MakeEmbed(winners);
            message.Content = "Reroll a user or push message?";
            message.Components = MakeMessageComponents(winners, context.InteractionId);
        });
    }

    private static MessageComponent MakeMessageComponents(SocketGuildUser[] winners, Ulid interactionId)
    {
        List<ActionRowBuilder> rows = MakeActionRows(winners, interactionId);
        return new ComponentBuilder().WithRows(rows).Build();
    }

    private static List<ActionRowBuilder> MakeActionRows(SocketGuildUser[] winners, Ulid interActionId)
    {
        IEnumerable<SelectMenuBuilder> selectMenuBuilders = MakeBuilders(winners, interActionId);
        List<ActionRowBuilder> rows = [.. selectMenuBuilders.Select(builder => new ActionRowBuilder().WithSelectMenu(builder))];
        rows.Add(new ActionRowBuilder().WithButton("Push Message", interActionId.ToString(), ButtonStyle.Primary));
        return rows;
    }

    private bool TryGetInteractionContext(SocketMessageComponent component, [NotNullWhen(true)] out InteractionContext? context)
    {
        string parsingString = component.Data.CustomId;

        int underScoreIndex = parsingString.LastIndexOf('_');
        if (underScoreIndex != -1)
        {
            parsingString = parsingString[..underScoreIndex];
        }

        if (Ulid.TryParse(parsingString, out Ulid ulid) && InteractionContexts.TryGetValue(ulid, out context)) return true;

        context = null;
        return false;
    }

    private record InteractionContext(Ulid InteractionId, SocketGuildUser[] Winners, List<SocketGuildUser> Participants, IEmote Emote, SocketTextChannel PostingChannel);
}
