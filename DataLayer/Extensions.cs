using DataLayer.Model;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace DataLayer;
public static class Extensions
{
    public static Color NextDiscordColor(this Random random) => new(Convert.ToUInt32(random.Next(Convert.ToInt32(Color.MaxDecimalValue))));

    #region Invokation
    public static TType? Invoke<TType>(this MethodInfo method, object? obj, object?[]? parameters) => (TType?)method.Invoke(obj, parameters);

    public static TType? Invoke<TType>(this MethodInfo method) => (TType?)method.Invoke(null, null);

    public static async Task InvokeAsync(this MethodInfo method, object? obj, object?[]? parameters) => await (method.Invoke(obj, parameters) as Task ?? Task.CompletedTask);

    public static async Task InvokeAsync(this MethodInfo method) => await (method.Invoke(null, null) as Task ?? Task.CompletedTask);
    #endregion

    #region TimeFormat
    public static int EpochTime(this DateTime dateTime) => Convert.ToInt32((dateTime - DateTime.UnixEpoch).TotalSeconds);

    public static string ToDiscordString(this DateTimeOffset dateTimeOffset, TimeFormat format = TimeFormat.Default) => dateTimeOffset.DateTime.ToDiscordString(format);

    public static string ToDiscordString(this DateTime dateTime, TimeFormat format = TimeFormat.Default)
    {
        return $"<t:{dateTime.EpochTime()}{format switch
        {
            TimeFormat.ShortTime => ":t",
            TimeFormat.LongTime => ":T",
            TimeFormat.ShortDate => ":d",
            TimeFormat.LongDate => ":D",
            TimeFormat.ShortDateTime => ":f",
            TimeFormat.LongDateTime => ":F",
            TimeFormat.RelativeTime => ":R",
            _ => string.Empty
        }}>";
    }
    #endregion

    public static void Reset(this EntityEntry entity)
    {
        switch (entity.State)
        {
            case EntityState.Modified:
            case EntityState.Deleted:
                entity.State = EntityState.Modified; //Revert changes made to deleted entity.
                entity.State = EntityState.Unchanged;
                break;

            case EntityState.Added:
                entity.State = EntityState.Detached;
                break;
        }
    }

    public static void RunAsync(this Task task, Func<Exception, Task> onError)
    {
        YieldAwaitable yield = Task.Yield();
        Task downloadTask = task.ContinueWith(async task =>
        {
            await yield;

            try
            {
                await task;
            }
            catch (Exception ex)
            {
                await onError(ex);
            }
        });
    }

    public static string GetChannelMention(this IGuildChannel channel) => $"<#{channel.Id}>";
    public static string GetChannelMention(this IChannel channel) => $"<#{channel.Id}>";

    public static bool OlderThan(this DateTimeOffset dateTimeOffset, TimeSpan timeSpan) => DateTimeOffset.UtcNow - dateTimeOffset < timeSpan;

    public static ContainerBuilder GetContainerBuilder(this SocketMessageComponent component, out ComponentBuilderV2 componentsBuilder)
    {
        if ((component.Message.Flags & MessageFlags.ComponentsV2) is not MessageFlags.ComponentsV2) 
            throw new InvalidOperationException($"The message must have {nameof(MessageFlags.ComponentsV2)} {nameof(MessageFlags)}.");

        if ((componentsBuilder = component.Message.Components.ToBuilder()).Components.FirstOrDefault() is not ContainerBuilder builder) 
            throw new InvalidOperationException($"The first component of the message must be a {nameof(ContainerBuilder)} in order to extract it.");

        return builder;
    }

    public static IEnumerable<EmbedBuilder> SplitEmbedBuilderIfTooLong(this EmbedBuilder embedBuilder, Func<EmbedBuilder>? embedBuilderFactory = null)
    {
        embedBuilderFactory ??= () => new();

        if (embedBuilder.Length <= EmbedBuilder.MaxEmbedLength)
        {
            yield return embedBuilder;
            yield break;
        }
        
        EmbedBuilder overflowBuilder;
        List<EmbedFieldBuilder> removedFieldsReverseOrder;

        int embedCount = 1;
        embedBuilder.Title += $" | Part [{embedCount}]";

        do
        {
            overflowBuilder = embedBuilderFactory();
            overflowBuilder.Title += $" | Part [{++embedCount}]";

            removedFieldsReverseOrder = [];

            do
            {
                removedFieldsReverseOrder.Add(embedBuilder.Fields[^1]);
                embedBuilder.Fields.RemoveAt(embedBuilder.Fields.Count - 1);
            }
            while (embedBuilder.Length > EmbedBuilder.MaxEmbedLength);

            yield return embedBuilder;

            removedFieldsReverseOrder.Reverse();
            overflowBuilder.Fields.AddRange(removedFieldsReverseOrder);

            if (overflowBuilder.Length <= EmbedBuilder.MaxEmbedLength)
            {
                yield return overflowBuilder;
                break;
            }

            // If the overflowBuilder is still too long, repeat the process
            embedBuilder = overflowBuilder;
        }
        while (true);
    }

    #region Commands
    public static SocketApplicationCommandOption GetOptionWithName(this IReadOnlyCollection<SocketApplicationCommandOption> options, string optionName)
        => options.First(option => option.Name.Equals(optionName));

    public static SocketApplicationCommandOption GetOptionWithName(this SocketApplicationCommandOption option, string optionName)
        => GetOptionWithName(option.Options, optionName);

    public static SocketApplicationCommandOption GetOptionWithName(this SocketApplicationCommand command, string optionName)
        => GetOptionWithName(command.Options, optionName);

    public static string GetMention(this SocketApplicationCommand command, string? subCommandName = null)
    {
        StringBuilder builder = new(256);
        builder.Append("</");
        builder.Append(command.Name);

        if (subCommandName is not null)
        {
            builder.Append(' ');
            builder.Append(subCommandName);
        }

        builder.Append(':');
        builder.Append(command.Id);
        builder.Append('>');

        return builder.ToString();
    }

    public static string GetMention(this SocketApplicationCommand command)
    {
        StringBuilder builder = new(256);
        builder.Append("</");
        builder.Append(command.Name);
        builder.Append(':');
        builder.Append(command.Id);
        builder.Append('>');

        return builder.ToString();
    }
    #endregion Commands
}
