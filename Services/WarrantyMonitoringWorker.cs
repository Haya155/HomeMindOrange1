namespace HomeMindOrange1.Services;

public sealed class WarrantyMonitoringWorker(IServiceScopeFactory scopes, ILogger<WarrantyMonitoringWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RunOnce(stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        while (await timer.WaitForNextTickAsync(stoppingToken)) await RunOnce(stoppingToken);
    }
    private async Task RunOnce(CancellationToken ct)
    {
        try { using var scope = scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<SmartWarrantyMonitoringService>().RunAsync(ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex) { log.LogError(ex, "Warranty monitoring failed"); }
    }
}
