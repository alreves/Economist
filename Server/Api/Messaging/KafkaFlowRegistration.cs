using Confluent.Kafka;
using Economist.Messaging;
using KafkaFlow;

namespace Api.Messaging;

public static class KafkaFlowRegistration
{
    public const string RegisterDocumentProducerName = "register-document-events";

    public static IServiceCollection AddRegisterDocumentKafkaFlow(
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

        services.AddKafkaFlowHostedService(kafka => kafka
            .UseMicrosoftLog()
            .AddCluster(cluster => cluster
                .WithBrokers(brokers)
                .AddProducer(RegisterDocumentProducerName, producer => producer
                    .DefaultTopic(topic)
                    .WithProducerConfig(new ProducerConfig
                    {
                        EnableIdempotence = true
                    })
                    .WithAcks(KafkaFlow.Acks.All))));

        return services;
    }
}
