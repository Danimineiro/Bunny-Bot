using DataLayer.Components;
using Discord;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics.CodeAnalysis;

namespace DiscordBot;
public static class ServiceExtensions
{
    public static void AddInitializeableSingleton<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>(this IServiceCollection collection) where TImplementation : class, IServiceInitializable
    {
        collection.AddSingleton<IServiceInitializable, TImplementation>();
    }

    public static void AddInitializeableSingleton<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>(this IServiceCollection collection) where TService : class where TImplementation : class, IServiceInitializable, TService
    {
        collection.AddSingleton<TService, TImplementation>();
        collection.AddSingleton(provider => (IServiceInitializable)provider.GetRequiredService<TService>());
    }

    public static void AddSingletonAlsoAs<TService, TSearchService>(this IServiceCollection collection) where TService : class where TSearchService : TService
    {
        collection.AddSingleton(provider => (TService)provider.GetRequiredService(typeof(TSearchService)));
    }

    public static async Task<GuildEmote> GetGuildEmote(this IDiscordClient client, ulong guildId, ulong emoteId) => await (await client.GetGuildAsync(guildId)).GetEmoteAsync(emoteId);
}
