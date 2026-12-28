using KafkaFlow.Producers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Economist.Outbox;

public static class OutboxServiceCollectionExtensions
{
    public static IServiceCollection AddOutboxRelay<TDbContext>(
        this IServiceCollection services,
        string producerName)
        where TDbContext : DbContext, IOutboxDbContext
    {
        services.AddHostedService(provider => new OutboxRelay<TDbContext>(
            provider.GetRequiredService<IProducerAccessor>(),
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<ILogger<OutboxRelay<TDbContext>>>(),
            producerName));
        return services;
    }
}
