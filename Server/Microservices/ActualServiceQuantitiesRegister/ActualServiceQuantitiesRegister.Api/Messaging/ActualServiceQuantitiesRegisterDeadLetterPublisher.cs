using System.Text;
using Confluent.Kafka;
using Economist.Messaging;
using KafkaFlow;
using KafkaFlow.Producers;

namespace ActualServiceQuantitiesRegister.Api.Messaging;

public sealed class ActualServiceQuantitiesRegisterDeadLetterPublisher
{
    private readonly IProducerAccessor _producerAccessor;
    private readonly ILogger<ActualServiceQuantitiesRegisterDeadLetterPublisher> _logger;
    private readonly string _deadLetterTopic;

    public ActualServiceQuantitiesRegisterDeadLetterPublisher(
        IProducerAccessor producerAccessor,
        IConfiguration configuration,
        ILogger<ActualServiceQuantitiesRegisterDeadLetterPublisher> logger)
    {
        _producerAccessor = producerAccessor;
        _logger = logger;
        var topic = configuration["Kafka:Topic"]
            ?? MessagingTopics.ActualServiceQuantitiesRegister;
        _deadLetterTopic = configuration["Kafka:DeadLetterTopic"] ?? $"{topic}.dlq";
    }

    public async Task<bool> TryPublishAsync(
        IMessageContext context,
        byte[] rawPayload,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var position = GetPosition(context);
        try
        {
            var headers = new MessageHeaders();
            foreach (var header in context.Headers)
            {
                headers.Add(header.Key, header.Value);
            }

            var reason = exception.Message.Length > 1000
                ? exception.Message[..1000]
                : exception.Message;
            headers.SetString("dead-letter-reason", reason);
            headers.SetString("dead-letter-at", DateTime.UtcNow.ToString("O"));

            var producer = _producerAccessor.GetProducer(
                KafkaFlowRegistration.DeadLetterProducerName);
            var delivery = await producer.ProduceAsync(
                _deadLetterTopic,
                NormalizeKey(context.Message.Key),
                rawPayload,
                headers);
            if (delivery.Status != PersistenceStatus.Persisted)
            {
                throw new InvalidOperationException(
                    $"Kafka did not persist dead-letter message at {position}.");
            }

            KafkaTelemetry.RecordDeadLetter(
                context.ConsumerContext.Topic,
                _deadLetterTopic);

            _logger.LogError(
                exception,
                "Invalid Kafka message {Position} was moved to {DeadLetterTopic}",
                position,
                _deadLetterTopic);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception deadLetterException)
        {
            _logger.LogError(
                deadLetterException,
                "Failed to move invalid Kafka message {Position} to {DeadLetterTopic}; retrying",
                position,
                _deadLetterTopic);
            return false;
        }
    }

    private static object? NormalizeKey(object? key) => key switch
    {
        null => null,
        byte[] bytes => Encoding.UTF8.GetString(bytes),
        string value => value,
        _ => key.ToString()
    };

    private static string GetPosition(IMessageContext context) =>
        $"{context.ConsumerContext.Topic}[{context.ConsumerContext.Partition}]@{context.ConsumerContext.Offset}";
}
