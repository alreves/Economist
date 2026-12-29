using Confluent.Kafka;
using Economist.Messaging;
using KafkaFlow;

namespace ActualServiceQuantities.Api.Messaging;

public static class KafkaFlowRegistration
{
    public const string ProducerName = "actual-service-quantities-register";

    public static IServiceCollection AddActualServiceQuantitiesKafkaFlow(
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
        services.AddKafkaFlowHostedService(kafka => kafka
            .UseMicrosoftLog()
            .AddCluster(cluster => cluster
                .WithBrokers(brokers)
                .AddProducer(ProducerName, producer => producer
                    .DefaultTopic(topic)
                    .WithProducerConfig(new ProducerConfig
                    {
                        EnableIdempotence = true
                    })
                    .WithAcks(KafkaFlow.Acks.All))));
        return services;
    }
}
