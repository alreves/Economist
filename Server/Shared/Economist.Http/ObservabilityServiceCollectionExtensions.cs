using System.Diagnostics;
using Economist.Messaging;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Economist.Http;

public static class HttpTelemetry
{
    public const string ActivitySourceName = "Economist.Http";
    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
}

public static class ObservabilityServiceCollectionExtensions
{
    public static IServiceCollection AddEconomistObservability(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName)
    {
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions["correlationId"] =
                    CorrelationContext.CurrentCorrelationId;
                if (Activity.Current is { } activity)
                {
                    context.ProblemDetails.Extensions["traceId"] =
                        activity.TraceId.ToString();
                    context.ProblemDetails.Extensions["spanId"] =
                        activity.SpanId.ToString();
                }
            };
        });
        services.AddExceptionHandler<EconomistExceptionHandler>();

        var configuredEndpoint = configuration["Observability:OtlpEndpoint"]
            ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");
        var otlpEndpoint = Uri.TryCreate(
            configuredEndpoint,
            UriKind.Absolute,
            out var endpoint)
            ? endpoint
            : null;

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(HttpTelemetry.ActivitySourceName)
                    .AddSource(KafkaTelemetry.ActivitySourceName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddNpgsql();
                if (otlpEndpoint is not null)
                {
                    tracing.AddOtlpExporter(options => options.Endpoint = otlpEndpoint);
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddMeter(KafkaTelemetry.MeterName, "Economist.Outbox");
                if (otlpEndpoint is not null)
                {
                    metrics.AddOtlpExporter(options => options.Endpoint = otlpEndpoint);
                }
            });

        return services;
    }

    public static IApplicationBuilder UseEconomistObservability(
        this IApplicationBuilder app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages(async context =>
        {
            var httpContext = context.HttpContext;
            var statusCode = httpContext.Response.StatusCode;
            var title = statusCode switch
            {
                StatusCodes.Status400BadRequest => "Некорректный запрос",
                StatusCodes.Status401Unauthorized => "Требуется авторизация",
                StatusCodes.Status403Forbidden => "Доступ запрещён",
                StatusCodes.Status404NotFound => "Ресурс не найден",
                StatusCodes.Status409Conflict => "Конфликт состояния",
                _ => "Ошибка запроса"
            };
            await Results.Problem(
                    EconomistExceptionHandler.CreateProblem(
                        httpContext,
                        statusCode,
                        title,
                        detail: null))
                .ExecuteAsync(httpContext);
        });
        return app;
    }
}
