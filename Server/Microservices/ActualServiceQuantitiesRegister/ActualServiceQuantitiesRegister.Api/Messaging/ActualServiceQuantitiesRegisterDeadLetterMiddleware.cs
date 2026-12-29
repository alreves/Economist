using System.Text;
using System.Text.Json;
using KafkaFlow;

namespace ActualServiceQuantitiesRegister.Api.Messaging;

public sealed class ActualServiceQuantitiesRegisterDeadLetterMiddleware : IMessageMiddleware
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private readonly ActualServiceQuantitiesRegisterDeadLetterPublisher _deadLetterPublisher;
    private readonly ILogger<ActualServiceQuantitiesRegisterDeadLetterMiddleware> _logger;

    public ActualServiceQuantitiesRegisterDeadLetterMiddleware(
        ActualServiceQuantitiesRegisterDeadLetterPublisher deadLetterPublisher,
        ILogger<ActualServiceQuantitiesRegisterDeadLetterMiddleware> logger)
    {
        _deadLetterPublisher = deadLetterPublisher;
        _logger = logger;
    }

    public async Task Invoke(IMessageContext context, MiddlewareDelegate next)
    {
        var cancellationToken = context.ConsumerContext.WorkerStopped;
        var position = GetPosition(context);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await next(context);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (JsonException ex)
            {
                var rawPayload = GetPayloadBytes(context.Message.Value);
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
                    "KafkaFlow consumer pipeline failed for Kafka message {Position}; retrying",
                    position);
            }

            await Task.Delay(RetryDelay, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private static byte[] GetPayloadBytes(object? value) => value switch
    {
        byte[] bytes => bytes,
        ReadOnlyMemory<byte> memory => memory.ToArray(),
        string text => Encoding.UTF8.GetBytes(text),
        null => [],
        _ => throw new JsonException($"Unsupported Kafka payload type {value.GetType().Name}.")
    };

    private static string GetPosition(IMessageContext context) =>
        $"{context.ConsumerContext.Topic}[{context.ConsumerContext.Partition}]@{context.ConsumerContext.Offset}";
}
