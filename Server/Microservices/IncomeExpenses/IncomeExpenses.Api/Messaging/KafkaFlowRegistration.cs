using Confluent.Kafka;
using Economist.Messaging;
using KafkaFlow;

namespace IncomeExpenses.Api.Messaging;

public static class KafkaFlowRegistration
{
    public const string DocumentProducerName = "income-expense-input-events";

    public static IServiceCollection AddIncomeExpensesKafkaFlow(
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
                .AddProducer(DocumentProducerName, producer => producer
                    .DefaultTopic(topic)
                    .WithProducerConfig(new ProducerConfig
                    {
                        EnableIdempotence = true
                    })
                    .WithAcks(KafkaFlow.Acks.All))));
        return services;
    }
}
