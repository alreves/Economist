using System.Diagnostics;
using System.Text.Json;
using Economist.Messaging;
using Economist.Outbox;

namespace Economist.Data.Tests;

public sealed class OutboxTelemetryTests
{
    [Fact]
    public void Create_PreservesCorrelationContextForBackgroundPublishing()
    {
        using var activity = new Activity("test-request").Start();
        CorrelationContext.SetCurrent("correlation-test-1");

        var message = OutboxMessage.Create(
            "test-topic",
            "test-key",
            "TestMessage",
            "{\"value\":42}",
            DateTime.UtcNow);

        using var document = JsonDocument.Parse(message.Payload);
        Assert.Equal(
            "correlation-test-1",
            document.RootElement
                .GetProperty(CorrelationContext.OutboxPayloadProperty)
                .GetString());
        Assert.False(string.IsNullOrWhiteSpace(
            document.RootElement
                .GetProperty(CorrelationContext.OutboxTraceParentProperty)
                .GetString()));
        Assert.Equal(42, document.RootElement.GetProperty("value").GetInt32());
    }
}
