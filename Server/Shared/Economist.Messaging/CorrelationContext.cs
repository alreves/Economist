using System.Diagnostics;

namespace Economist.Messaging;

public static class CorrelationContext
{
    public const string HttpHeaderName = "X-Correlation-ID";
    public const string KafkaHeaderName = "x-correlation-id";
    public const string TraceParentHeaderName = "traceparent";
    public const string BaggageKey = "economist.correlation_id";
    public const string ActivityTagName = "economist.correlation_id";
    public const string OutboxPayloadProperty = "_economistCorrelationId";
    public const string OutboxTraceParentProperty = "_economistTraceParent";

    public static string? CurrentCorrelationId =>
        Activity.Current?.GetBaggageItem(BaggageKey)
        ?? Activity.Current?.GetTagItem(ActivityTagName) as string;

    public static string? CurrentTraceParent => Activity.Current?.Id;

    public static string NormalizeOrCreate(string? value)
    {
        var normalized = value?.Trim();
        if (!string.IsNullOrWhiteSpace(normalized)
            && normalized.Length <= 128
            && normalized.All(IsAllowedCharacter))
        {
            return normalized;
        }

        return Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
    }

    public static void SetCurrent(string correlationId)
    {
        var activity = Activity.Current;
        if (activity is null)
        {
            return;
        }

        activity.SetBaggage(BaggageKey, correlationId);
        activity.SetTag(ActivityTagName, correlationId);
    }

    public static void AddToRequest(HttpRequestMessage request)
    {
        var correlationId = CurrentCorrelationId ?? NormalizeOrCreate(null);
        request.Headers.Remove(HttpHeaderName);
        request.Headers.TryAddWithoutValidation(HttpHeaderName, correlationId);
    }

    private static bool IsAllowedCharacter(char value) =>
        char.IsLetterOrDigit(value)
        || value is '-' or '_' or '.' or ':';
}
