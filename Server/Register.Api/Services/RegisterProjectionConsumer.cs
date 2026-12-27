using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Economist.Messaging;

namespace Register.Api.Services;

public class RegisterProjectionConsumer : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RegisterProjectionConsumer> _logger;

    public RegisterProjectionConsumer(
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        ILogger<RegisterProjectionConsumer> logger)
    {
        _configuration = configuration;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue("Kafka:Enabled", false))
        {
            return;
        }

        var bootstrapServers = _configuration["Kafka:BootstrapServers"]
            ?? throw new InvalidOperationException("Kafka:BootstrapServers is not configured.");
        var topic = _configuration["Kafka:Topic"] ?? MessagingTopics.IncomeExpensesRegister;
        var deadLetterTopic = _configuration["Kafka:DeadLetterTopic"] ?? $"{topic}.dlq";
        var groupId = _configuration["Kafka:GroupId"] ?? "income-expenses-register";
        var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false
        }).Build();
        using var deadLetterProducer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true
        }).Build();
        consumer.Subscribe(topic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result = null;
                try
                {
                    result = consumer.Consume(TimeSpan.FromSeconds(1));
                    if (result?.Message is null)
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(result.Message.Value))
                    {
                        throw new JsonException("Kafka message is empty or null.");
                    }

                    var integrationEvent = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
                        result.Message.Value,
                        JsonOptions)
                        ?? throw new JsonException("Kafka message is empty.");
                    using var scope = _scopeFactory.CreateScope();
                    var applier = scope.ServiceProvider
                        .GetRequiredService<RegisterProjectionApplier>();
                    await applier.ApplyAsync(integrationEvent, stoppingToken);
                    consumer.Commit(result);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (ConsumeException ex)
                    when (ex.Error.Code == ErrorCode.UnknownTopicOrPart)
                {
                    _logger.LogInformation(
                        "Kafka topic {Topic} is not available yet; waiting for creation",
                        topic);
                    await Task.Delay(TimeSpan.FromMilliseconds(500), stoppingToken);
                }
                catch (Exception ex)
                {
                    if (result is not null && ex is JsonException or InvalidDataException)
                    {
                        try
                        {
                            await DeadLetterAsync(
                                deadLetterProducer,
                                deadLetterTopic,
                                result,
                                ex,
                                stoppingToken);
                            consumer.Commit(result);
                            _logger.LogError(
                                ex,
                                "Invalid Kafka message at {TopicPartitionOffset} was moved to {DeadLetterTopic}",
                                result.TopicPartitionOffset,
                                deadLetterTopic);
                            continue;
                        }
                        catch (Exception deadLetterException)
                            when (deadLetterException is not OperationCanceledException)
                        {
                            _logger.LogError(
                                deadLetterException,
                                "Failed to move invalid Kafka message at {TopicPartitionOffset} to {DeadLetterTopic}",
                                result.TopicPartitionOffset,
                                deadLetterTopic);
                        }
                    }

                    _logger.LogError(
                        ex,
                        "Register projection failed for Kafka message at {TopicPartitionOffset}",
                        result?.TopicPartitionOffset);
                    if (result is not null)
                    {
                        consumer.Seek(result.TopicPartitionOffset);
                    }

                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
        }
        finally
        {
            consumer.Close();
            consumer.Dispose();
        }
    }

    private static async Task DeadLetterAsync(
        IProducer<string, string> producer,
        string deadLetterTopic,
        ConsumeResult<string, string> result,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var headers = new Headers();
        foreach (var header in result.Message.Headers)
        {
            headers.Add(header.Key, header.GetValueBytes());
        }

        var reason = exception.Message.Length > 1000
            ? exception.Message[..1000]
            : exception.Message;
        headers.Add("dead-letter-reason", Encoding.UTF8.GetBytes(reason));
        headers.Add(
            "dead-letter-at",
            Encoding.UTF8.GetBytes(DateTime.UtcNow.ToString("O")));

        var deadLetter = new Message<string, string>
        {
            Key = result.Message.Key,
            Value = result.Message.Value ?? string.Empty,
            Headers = headers
        };
        var delivery = await producer.ProduceAsync(
            deadLetterTopic,
            deadLetter,
            cancellationToken);
        if (delivery.Status != PersistenceStatus.Persisted)
        {
            throw new InvalidOperationException(
                $"Kafka did not persist dead-letter message at {result.TopicPartitionOffset}.");
        }
    }
}
