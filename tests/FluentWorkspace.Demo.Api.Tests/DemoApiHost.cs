using FluentWorkspace.Demo.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FluentWorkspace.Demo.Api.Tests;

/// <summary>Runs the real demo API on Kestrel with an ephemeral loopback port.</summary>
public sealed class DemoApiHost : IAsyncLifetime
{
    public const string AllowedOrigin = "http://client.test";

    private WebApplication? app;

    public int SessionLimit { get; init; } = 100;

    public Uri BaseAddress { get; private set; } = null!;

    public HttpClient CreateHttpClient() => new() { BaseAddress = BaseAddress };

    public WorkspaceApiClient CreateClient() => new(CreateHttpClient());

    public async Task<WorkspaceApiClient> StartSessionAsync(DateTime? localNow = null)
    {
        var client = CreateClient();
        await client.StartSessionAsync(localNow ?? DateTime.Now, TestContext.Current.CancellationToken);
        return client;
    }

    public async ValueTask InitializeAsync()
    {
        app = DemoApi.Create([], builder =>
        {
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = AllowedOrigin,
                ["Sessions:Limit"] = SessionLimit.ToString(),
            });
        });
        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        BaseAddress = new Uri(address.EndsWith('/') ? address : address + "/");
    }

    public async ValueTask DisposeAsync()
    {
        if (app is not null) await app.DisposeAsync();
    }
}
