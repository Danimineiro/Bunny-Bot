using DataLayer.Components.Services;
using DataLayer.Components.Services.Commands;
using Discord;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics.CodeAnalysis;

namespace DiscordBot;

public static class ServiceExtensions
{
    public static IServiceCollection AddInitializeableSingleton<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>(this IServiceCollection collection) where TImplementation : class, IServiceInitializable
    {
        return collection.AddSingleton<IServiceInitializable, TImplementation>();
    }

    public static IServiceCollection AddInitializeableSingleton<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>(this IServiceCollection collection) where TService : class where TImplementation : class, IServiceInitializable, TService
    {
        return collection.AddSingleton<TService, TImplementation>()
            .AddSingleton(provider => (IServiceInitializable)provider.GetRequiredService<TService>());
    }

    public static IServiceCollection AddSingletonAlsoAs<TService, TSearchService>(this IServiceCollection collection) where TService : class where TSearchService : TService
    {
        return collection.AddSingleton(provider => (TService)provider.GetRequiredService<TSearchService>());
    }

    public static IServiceCollection AddKeyedTransientCommand<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>(this IServiceCollection collection)
        where TImplementation : class, IInjectableCommand<TImplementation>, IInjectableCommand
    {
        return collection.AddKeyedTransient<IInjectableCommand, TImplementation>(TImplementation.CommandName)
            .AddTransient<IInjectableCommand, TImplementation>();
    }

    public static IServiceCollection AddKeyedSingletonCommand<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>(this IServiceCollection collection)
        where TImplementation : class, IInjectableCommand<TImplementation>, IInjectableCommand
    {
        return collection.AddKeyedSingleton<IInjectableCommand, TImplementation>(TImplementation.CommandName)
            .AddSingleton<IInjectableCommand, TImplementation>(provider => (TImplementation)provider.GetRequiredKeyedService<IInjectableCommand>(TImplementation.CommandName));
    }


    public static async Task<GuildEmote> GetGuildEmote(this IDiscordClient client, ulong guildId, ulong emoteId) => await (await client.GetGuildAsync(guildId)).GetEmoteAsync(emoteId);
}
