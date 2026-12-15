using BindSharp;
using Vibra.Modules.Streaming.Application.Services;

namespace Vibra.Worker;

/// <summary>
/// Procesa los trabajos de ingesta de uno en uno. Cuando no hay ninguno, o el último no se pudo
/// terminar, espera <c>Ingest:PollInterval</c>.
/// </summary>
public sealed class IngestWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<IngestWorker> _logger;
    private readonly TimeSpan _pollInterval;

    public IngestWorker(
        IServiceScopeFactory scopes,
        IConfiguration configuration,
        TimeProvider timeProvider,
        ILogger<IngestWorker> logger)
    {
        _scopes = scopes;
        _timeProvider = timeProvider;
        _logger = logger;
        _pollInterval = configuration.GetValue("Ingest:PollInterval", TimeSpan.FromSeconds(5));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Worker de ingesta iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            if (!await ProcessNextAsync(stoppingToken))
                await Task.Delay(_pollInterval, _timeProvider, stoppingToken);
        }
    }

    private async Task<bool> ProcessNextAsync(CancellationToken stoppingToken)
    {
        await using var scope = _scopes.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IIngestProcessor>()
            .ProcessNextAsync(stoppingToken)
            .MatchAsync(
                processed => processed,
                error =>
                {
                    _logger.LogError(error.Cause, "No se pudo procesar la ingesta: {ErrorType}", error.GetType().Name);

                    return false;
                });
    }
}
