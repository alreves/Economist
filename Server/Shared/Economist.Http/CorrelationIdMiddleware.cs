using System.Diagnostics;
using Economist.Messaging;

namespace Economist.Http;

public sealed class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        using var fallbackActivity = Activity.Current is null
            ? HttpTelemetry.ActivitySource.StartActivity(
                $"HTTP {context.Request.Method}",
                ActivityKind.Server)
            : null;
        var requestedCorrelationId = context.Request.Headers[
            CorrelationContext.HttpHeaderName].FirstOrDefault();
        var correlationId = CorrelationContext.NormalizeOrCreate(
            requestedCorrelationId);
        CorrelationContext.SetCurrent(correlationId);
        context.Items[CorrelationContext.HttpHeaderName] = correlationId;
        context.Response.Headers[CorrelationContext.HttpHeaderName] = correlationId;

        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId,
            ["TraceId"] = Activity.Current?.TraceId.ToString(),
            ["RequestPath"] = context.Request.Path.Value
        });
        await _next(context);
    }
}
