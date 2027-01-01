using System.Diagnostics;
using System.Text.Json;
using Economist.Messaging;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Economist.Http;

public sealed class EconomistExceptionHandler : IExceptionHandler
{
    private readonly IHostEnvironment _environment;
    private readonly ILogger<EconomistExceptionHandler> _logger;

    public EconomistExceptionHandler(
        IHostEnvironment environment,
        ILogger<EconomistExceptionHandler> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = Map(exception);
        if (statusCode >= 500)
        {
            _logger.LogError(
                exception,
                "Unhandled request exception for {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                exception,
                "Request failed with status {StatusCode} for {Method} {Path}",
                statusCode,
                httpContext.Request.Method,
                httpContext.Request.Path);
        }

        await Results.Problem(
                CreateProblem(httpContext, statusCode, title, detail))
            .ExecuteAsync(httpContext);
        return true;
    }

    private (int StatusCode, string Title, string Detail) Map(Exception exception) =>
        exception switch
        {
            ArgumentException argumentException => (
                StatusCodes.Status400BadRequest,
                "Некорректный запрос",
                argumentException.Message),
            InvalidDataException invalidDataException => (
                StatusCodes.Status400BadRequest,
                "Некорректные данные",
                invalidDataException.Message),
            BadHttpRequestException badHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "Некорректный запрос",
                badHttpRequestException.Message),
            JsonException jsonException => (
                StatusCodes.Status400BadRequest,
                "Некорректный JSON",
                jsonException.Message),
            KeyNotFoundException keyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Ресурс не найден",
                keyNotFoundException.Message),
            UnauthorizedAccessException unauthorizedAccessException => (
                StatusCodes.Status403Forbidden,
                "Доступ запрещён",
                unauthorizedAccessException.Message),
            InvalidOperationException invalidOperationException => (
                StatusCodes.Status409Conflict,
                "Конфликт состояния",
                invalidOperationException.Message),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Внутренняя ошибка сервера",
                _environment.IsDevelopment()
                    ? exception.Message
                    : "Операция не выполнена. Обратитесь к администратору.")
        };

    internal static ProblemDetails CreateProblem(
        HttpContext context,
        int statusCode,
        string title,
        string? detail)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["correlationId"] = context.Items.TryGetValue(
            CorrelationContext.HttpHeaderName,
            out var correlationId)
            ? correlationId
            : CorrelationContext.CurrentCorrelationId;
        if (Activity.Current is { } activity)
        {
            problem.Extensions["traceId"] = activity.TraceId.ToString();
            problem.Extensions["spanId"] = activity.SpanId.ToString();
        }

        return problem;
    }
}
