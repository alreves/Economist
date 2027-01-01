using System.Text.Json;
using Confluent.Kafka;
using Economist.Messaging;
using KafkaFlow;
using KafkaFlow.Serializer;

namespace ServiceCostCalculations.Api.Messaging;

public static class KafkaFlowRegistration
{
    public const string CommandProducerName = "service-cost-calculation-commands";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IServiceCollection AddServiceCostCalculationsKafkaFlow(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        if (!configuration.GetValue("Kafka:Enabled", false))
        {
            return services;
        }

        var brokers = (configuration["Kafka:BootstrapServers"]
                ?? throw new InvalidOperationException("Kafka:BootstrapServers is not configured."))
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var topic = configuration["Kafka:Topic"]
            ?? MessagingTopics.ServiceCostCalculationCommands;
        var groupId = configuration["Kafka:GroupId"]
            ?? "service-cost-calculation-processor";
        var cancellationTopic = configuration["Kafka:CancellationTopic"]
            ?? MessagingTopics.ServiceCostCalculationCancellations;
        var cancellationGroupId = configuration["Kafka:CancellationGroupId"]
            ?? "service-cost-calculation-cancellation-processor";
        services.AddKafkaFlowHostedService(kafka => kafka
            .UseMicrosoftLog()
            .AddCluster(cluster => cluster
                .WithBrokers(brokers)
                .AddProducer(CommandProducerName, producer => producer
                    .DefaultTopic(topic)
                    .WithProducerConfig(new ProducerConfig
                    {
                        EnableIdempotence = true
                    })
                    .WithAcks(KafkaFlow.Acks.All))
                .AddConsumer(consumer => consumer
                    .Topic(topic)
                    .WithGroupId(groupId)
                    .WithAutoOffsetReset(KafkaFlow.AutoOffsetReset.Earliest)
                    .WithBufferSize(100)
                    .WithWorkersCount(1)
                    .AddMiddlewares(middlewares => middlewares
                        .Add<EconomistKafkaActivityMiddleware>(MiddlewareLifetime.Singleton)
                        .AddSingleTypeDeserializer<ServiceCostCalculationRequestedEvent, JsonCoreDeserializer>(
                            _ => new JsonCoreDeserializer(JsonOptions))
                        .AddTypedHandlers(handlers => handlers
                            .AddHandler<ServiceCostCalculationProcessingHandler>())))
                .AddConsumer(consumer => consumer
                    .Topic(cancellationTopic)
                    .WithGroupId(cancellationGroupId)
                    .WithAutoOffsetReset(KafkaFlow.AutoOffsetReset.Earliest)
                    .WithBufferSize(100)
                    .WithWorkersCount(1)
                    .AddMiddlewares(middlewares => middlewares
                        .Add<EconomistKafkaActivityMiddleware>(MiddlewareLifetime.Singleton)
                        .AddSingleTypeDeserializer<ServiceCostCalculationCancellationRequestedEvent, JsonCoreDeserializer>(
                            _ => new JsonCoreDeserializer(JsonOptions))
                        .AddTypedHandlers(handlers => handlers
                            .AddHandler<ServiceCostCalculationCancellationHandler>())))));
        return services;
    }
}
