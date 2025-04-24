using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiscordBot;
public static class ServiceExtensions
{
    public static void AddSingletonAlsoAs<TService, TSearchService>(this IServiceCollection collection) where TService : class where TSearchService : TService
    {
        collection.AddSingleton(provider => (TService)provider.GetRequiredService(typeof(TSearchService)));
    }
}
