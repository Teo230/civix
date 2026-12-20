namespace Civix.Web.Installation;

// Register with the service manager before migrating, but finish before starting the scheduler and Kestrel.
public sealed class DatabaseInitialization(IServiceScopeFactory scopes, IConfiguration configuration) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<Installer>().InitializeAsync(configuration, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
