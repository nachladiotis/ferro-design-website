using Aspire.Hosting;
using Aspire.Hosting.Testing;
using FerroDesign.Tests;

[assembly: AssemblyFixture(typeof(AppHostFixture))]

namespace FerroDesign.Tests;

/// <summary>
/// The whole application with its containers, started once for all tests that ask for it.
/// Runs without volumes, so tests never touch the developer's local data.
/// </summary>
public sealed class AppHostFixture : IAsyncDisposable
{
    // The first run downloads the container images.
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(5);

    // Given here so that running the tests never writes a made-up password to the developer's user secrets.
    public const string BackofficePassword = "Parameters:backoffice-password=Test-Passw0rd!";

    private readonly Lazy<Task<DistributedApplication>> _app = new(StartAsync);

    public Task<DistributedApplication> App => _app.Value;

    private static async Task<DistributedApplication> StartAsync()
    {
        using var timeout = new CancellationTokenSource(StartTimeout);
        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.FerroDesign_AppHost>(["UseVolumes=false", BackofficePassword], timeout.Token);
        var app = await builder.BuildAsync(timeout.Token);
        try
        {
            await app.StartAsync(timeout.Token);
            await app.ResourceNotifications.WaitForResourceHealthyAsync("web", timeout.Token);
            return app;
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_app.IsValueCreated && _app.Value.IsCompletedSuccessfully)
        {
            await (await _app.Value).DisposeAsync();
        }
    }
}
