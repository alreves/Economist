using System.Text.Json;
using Economist.Messaging;
using KafkaFlow;
using Register.Api.Services;

namespace Register.Api.Messaging;

public sealed class RegisterProjectionHandler : IMessageHandler<RegisterDocumentChangedEvent>
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RegisterDeadLetterPublisher _deadLetterPublisher;
    private readonly ILogger<RegisterProjectionHandler> _logger;

    public RegisterProjectionHandler(
        IServiceScopeFactory scopeFactory,
        RegisterDeadLetterPublisher deadLetterPublisher,
        ILogger<RegisterProjectionHandler> logger)
    {
        _scopeFactory = scopeFactory;
        _deadLetterPublisher = deadLetterPublisher;
        _logger = logger;
    }

    public async Task Handle(
        IMessageContext context,
        RegisterDocumentChangedEvent message)
    {
        var cancellationToken = context.ConsumerContext.WorkerStopped;
        var position = GetPosition(context);
        var rawPayload = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var applier = scope.ServiceProvider.GetRequiredService<RegisterProjectionApplier>();
                await applier.ApplyAsync(message, cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (InvalidDataException ex)
            {
                if (await _deadLetterPublisher.TryPublishAsync(
                        context,
                        rawPayload,
                        ex,
                        cancellationToken))
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Register projection failed for Kafka message {Position}; retrying",
                    position);
            }

            await Task.Delay(RetryDelay, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private static string GetPosition(IMessageContext context) =>
        $"{context.ConsumerContext.Topic}[{context.ConsumerContext.Partition}]@{context.ConsumerContext.Offset}";
}
