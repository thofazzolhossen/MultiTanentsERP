using Microsoft.Extensions.Hosting;

namespace MultiTERP.IntegrationTests;

public sealed class TestDataSeedHostedService : IHostedService
{
    private readonly IServiceProvider _services;

    public TestDataSeedHostedService(IServiceProvider services)
    {
        _services = services;
    }

    public Task StartAsync(CancellationToken cancellationToken) =>
        TestDataSeeder.EnsureSeededAsync(_services, cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
