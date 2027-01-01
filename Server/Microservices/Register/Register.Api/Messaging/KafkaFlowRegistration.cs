using System.Text.Json;
using Confluent.Kafka;
using Economist.Messaging;
using KafkaFlow;
using KafkaFlow.Serializer;

namespace Register.Api.Messaging;

public static class KafkaFlowRegistration
{
    public const string DeadLetterProducerName = "register-dead-letters";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IServiceCollection AddRegisterConsumerKafkaFlow(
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
        var topic = configuration["Kafka:Topic"] ?? MessagingTopics.IncomeExpensesRegister;
        var groupId = configuration["Kafka:GroupId"] ?? "income-expenses-register";
        var deadLetterTopic = configuration["Kafka:DeadLetterTopic"] ?? $"{topic}.dlq";
        services.AddSingleton<RegisterDeadLetterPublisher>();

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
                        .Add<RegisterDeadLetterMiddleware>(MiddlewareLifetime.Singleton)
                        .Add<EconomistKafkaActivityMiddleware>(MiddlewareLifetime.Singleton)
                        .AddSingleTypeDeserializer<RegisterDocumentChangedEvent, JsonCoreDeserializer>(
                            _ => new JsonCoreDeserializer(JsonOptions))
                        .AddTypedHandlers(handlers => handlers
                            .AddHandler<RegisterProjectionHandler>()
                            .WhenNoHandlerFound(_ =>
                                throw new JsonException(
                                    "Kafka message is empty or has an unsupported type.")))))));

        return services;
    }
}
