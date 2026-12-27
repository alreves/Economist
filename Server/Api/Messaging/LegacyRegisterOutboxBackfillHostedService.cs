using Economist.Data.Services;

namespace Api.Messaging;

public sealed class LegacyRegisterOutboxBackfillHostedService : IHostedService
{
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LegacyRegisterOutboxBackfillHostedService> _logger;

    public LegacyRegisterOutboxBackfillHostedService(
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        ILogger<LegacyRegisterOutboxBackfillHostedService> logger)
    {
        _configuration = configuration;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue("Kafka:Enabled", false)
            || !_configuration.GetValue("Kafka:BackfillLegacyRegister", true))
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var backfill = scope.ServiceProvider.GetRequiredService<LegacyRegisterOutboxBackfillService>();
        var inserted = await backfill.BackfillAsync(cancellationToken);
        _logger.LogInformation(
            "Legacy income/expenses register backfill queued {MessageCount} outbox messages",
            inserted);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
