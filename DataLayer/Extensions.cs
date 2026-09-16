using DataLayer.Model;
using Discord;
using Discord.Rest;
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
    extension(Random random)
    {
        public Color NextDiscordColor() => new(Convert.ToUInt32(random.Next(Convert.ToInt32(Color.MaxDecimalValue))));
    }

    extension(MethodInfo method)
    {
        #region Invokation
        public TType? Invoke<TType>(object? obj, object?[]? parameters) => (TType?)method.Invoke(obj, parameters);

        public TType? Invoke<TType>() => (TType?)method.Invoke(null, null);

        public async Task InvokeAsync(object? obj, object?[]? parameters) => await (method.Invoke(obj, parameters) as Task ?? Task.CompletedTask);

        public async Task InvokeAsync() => await (method.Invoke(null, null) as Task ?? Task.CompletedTask);
    }

    extension(DateTime dateTime)
    {
        #endregion

        #region TimeFormat
        public int EpochTime() => Convert.ToInt32((dateTime - DateTime.UnixEpoch).TotalSeconds);

        public string ToDiscordString(TimeFormat format = TimeFormat.Default)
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
    }

    extension(DateTimeOffset dateTimeOffset)
    {
        public string ToDiscordString(TimeFormat format = TimeFormat.Default) => dateTimeOffset.DateTime.ToDiscordString(format);

        public bool OlderThan(TimeSpan timeSpan) => DateTimeOffset.UtcNow - dateTimeOffset < timeSpan;
    }

    extension(EntityEntry entity)
    {
    #endregion

        public void Reset()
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
    }

    extension(Task task)
    {
        public void RunAsync(Func<Exception, Task> onError)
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
    }

    extension<TChannel>(TChannel channel) where TChannel : IChannel
    {
        public string GetChannelMention() => $"<#{channel.Id}>";
    }

    extension(SocketForumChannel forumChannel)
    {
        public async IAsyncEnumerable<RestThreadChannel> GetRestThreadsAsync()
        {
            foreach (RestThreadChannel channel in await forumChannel.GetActiveThreadsAsync())
            {
                yield return channel;
            }

            const int maxAtOnce = 100;
            IReadOnlyCollection<RestThreadChannel> channels = await forumChannel.GetPublicArchivedThreadsAsync(maxAtOnce);

            while (channels.Count > 0)
            {
                DateTimeOffset earliest = DateTimeOffset.MaxValue;

                foreach (RestThreadChannel channel in channels)
                {
                    if (earliest > channel.ArchiveTimestamp) earliest = channel.ArchiveTimestamp;
                    yield return channel;
                }

                channels = await forumChannel.GetPublicArchivedThreadsAsync(maxAtOnce, earliest);
            }

            yield break;
        }
    }

    extension(SocketMessageComponent component)
    {
        public ContainerBuilder GetContainerBuilder(out ComponentBuilderV2 componentsBuilder)
        {
            if ((component.Message.Flags & MessageFlags.ComponentsV2) is not MessageFlags.ComponentsV2)
                throw new InvalidOperationException($"The message must have {nameof(MessageFlags.ComponentsV2)} {nameof(MessageFlags)}.");

            if ((componentsBuilder = component.Message.Components.ToBuilder()).Components.FirstOrDefault() is not ContainerBuilder builder)
                throw new InvalidOperationException($"The first component of the message must be a {nameof(ContainerBuilder)} in order to extract it.");

            return builder;
        }
    }

    extension(EmbedBuilder embedBuilder)
    {
        public IEnumerable<EmbedBuilder> SplitEmbedBuilderIfTooLong(Func<EmbedBuilder>? embedBuilderFactory = null)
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
    }

    extension(IReadOnlyCollection<SocketApplicationCommandOption> options)
    {
        #region Commands
        public SocketApplicationCommandOption GetOptionWithName(string optionName)
            => options.First(option => option.Name.Equals(optionName));
    }

    extension(SocketApplicationCommandOption option)
    {
        public SocketApplicationCommandOption GetOptionWithName(string optionName)
        => GetOptionWithName(option.Options, optionName);
    }

    extension(SocketApplicationCommand command)
    {
        public SocketApplicationCommandOption GetOptionWithName(string optionName) => GetOptionWithName(command.Options, optionName);

        public string GetMention(string? subCommandName = null)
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

        public string GetMention()
        {
            StringBuilder builder = new(256);
            builder.Append("</");
            builder.Append(command.Name);
            builder.Append(':');
            builder.Append(command.Id);
            builder.Append('>');

            return builder.ToString();
        }
    }
    #endregion Commands
}
