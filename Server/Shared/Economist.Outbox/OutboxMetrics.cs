using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Economist.Outbox;

public static class OutboxMetrics
{
    public const string MeterName = "Economist.Outbox";
    private static readonly Meter Meter = new(MeterName);
    private static readonly Counter<long> PublishedCounter = Meter.CreateCounter<long>(
        "economist.outbox.messages.published",
        unit: "{message}",
        description: "Outbox messages successfully published to Kafka.");
    private static readonly Counter<long> FailedCounter = Meter.CreateCounter<long>(
        "economist.outbox.messages.failed",
        unit: "{message}",
        description: "Outbox publish attempts that failed.");
    private static readonly Histogram<double> PublishDuration = Meter.CreateHistogram<double>(
        "economist.outbox.publish.duration",
        unit: "ms",
        description: "Time spent publishing an outbox message.");
    private static int _pendingMessages;
    private static readonly ObservableGauge<int> PendingMessages = Meter.CreateObservableGauge(
        "economist.outbox.pending_messages",
        () => Volatile.Read(ref _pendingMessages),
        unit: "{message}",
        description: "Outbox messages waiting to be published.");

    public static void RecordPending(int count)
    {
        Volatile.Write(ref _pendingMessages, Math.Max(0, count));
    }

    public static void RecordPublish(
        double durationMilliseconds,
        bool succeeded,
        string topic)
    {
        var tags = new TagList
        {
            { "messaging.system", "kafka" },
            { "messaging.destination.name", topic },
            { "outcome", succeeded ? "success" : "failure" }
        };
        if (succeeded) PublishedCounter.Add(1, tags);
        else FailedCounter.Add(1, tags);
        PublishDuration.Record(durationMilliseconds, tags);
    }
}
