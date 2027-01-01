using System.Text.Json;
using Confluent.Kafka;
using Economist.Messaging;
using KafkaFlow;
using KafkaFlow.Serializer;

namespace ActualServiceQuantitiesRegister.Api.Messaging;

public static class KafkaFlowRegistration
{
    public const string DeadLetterProducerName =
        "actual-service-quantities-register-dead-letters";
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public static IServiceCollection AddActualServiceQuantitiesRegisterKafkaFlow(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        if (!configuration.GetValue("Kafka:Enabled", false))
        {
            return services;
        }

        var brokers = (configuration["Kafka:BootstrapServers"]
                ?? throw new InvalidOperationException(
                    "Kafka:BootstrapServers is not configured."))
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var topic = configuration["Kafka:Topic"]
            ?? MessagingTopics.ActualServiceQuantitiesRegister;
        var groupId = configuration["Kafka:GroupId"]
            ?? "actual-service-quantities-register";
        var deadLetterTopic = configuration["Kafka:DeadLetterTopic"] ?? $"{topic}.dlq";
        services.AddSingleton<ActualServiceQuantitiesRegisterDeadLetterPublisher>();

        services.AddKafkaFlowHostedService(kafka => kafka
            .UseMicrosoftLog()
            .AddCluster(cluster => cluster
                .WithBrokers(brokers)
                .AddProducer(DeadLetterProducerName, producer => producer
                    .DefaultTopic(deadLetterTopic)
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
                        .Add<ActualServiceQuantitiesRegisterDeadLetterMiddleware>(
                            MiddlewareLifetime.Singleton)
                        .Add<EconomistKafkaActivityMiddleware>(
                            MiddlewareLifetime.Singleton)
                        .AddSingleTypeDeserializer<ActualServiceQuantityRegisterChangedEvent, JsonCoreDeserializer>(
                            _ => new JsonCoreDeserializer(JsonOptions))
                        .AddTypedHandlers(handlers => handlers
                            .AddHandler<ActualServiceQuantitiesRegisterProjectionHandler>()
                            .WhenNoHandlerFound(_ =>
                                throw new JsonException(
                                    "Kafka message is empty or has an unsupported type.")))))));
        return services;
    }
}
