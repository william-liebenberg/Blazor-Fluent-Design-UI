using System.Net;
using FluentWorkspace.Demo.Contracts;

namespace FluentWorkspace.Demo.Api.Tests;

public sealed class SessionTests(DemoApiHost host) : IClassFixture<DemoApiHost>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task New_session_returns_sample_workspace_anchored_to_the_callers_date()
    {
        var localNow = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 23, 30, 0);
        if ((localNow - DateTime.UtcNow).Duration() > TimeSpan.FromHours(15)) localNow = DateTime.Now;
        var client = await host.StartSessionAsync(localNow);

        var workspace = await client.GetWorkspaceAsync(Ct);

        Assert.Equal(client.SessionId, workspace.SessionId);
        Assert.Equal(DateOnly.FromDateTime(localNow), workspace.Today);
        Assert.Equal(9, workspace.Tasks.Count);
        Assert.Equal(["task-1", "task-2", "task-3", "task-4", "task-5", "task-6", "task-7", "task-8", "task-9"], workspace.Tasks.Select(t => t.Id));
        Assert.NotEmpty(workspace.Projects);
        Assert.NotEmpty(workspace.Team);
        Assert.NotEmpty(workspace.Events);
        Assert.Equal("Workspace", workspace.Settings.WorkspaceName);
    }

    [Fact]
    public async Task Sessions_are_isolated_from_each_other()
    {
        var first = await host.StartSessionAsync();
        var second = await host.StartSessionAsync();

        await first.DeleteTaskAsync("task-1", Ct);
        await first.SaveSettingsAsync(new WorkspaceSettings { WorkspaceName = "First" }, Ct);

        var other = await second.GetWorkspaceAsync(Ct);
        Assert.NotEqual(first.SessionId, second.SessionId);
        Assert.Contains(other.Tasks, t => t.Id == "task-1");
        Assert.Equal("Workspace", other.Settings.WorkspaceName);
    }

    [Fact]
    public async Task Local_time_far_from_the_server_clock_is_rejected()
    {
        var client = host.CreateClient();

        var error = await Assert.ThrowsAsync<WorkspaceApiException>(() => client.StartSessionAsync(DateTime.Now.AddHours(40), Ct));

        Assert.Equal(400, error.Status);
        Assert.Contains(nameof(StartSessionRequest.LocalNow), error.Errors.Keys);
        Assert.Null(client.SessionId);
    }

    [Fact]
    public async Task Request_without_session_header_is_a_bad_request()
    {
        using var http = host.CreateHttpClient();

        using var response = await http.GetAsync("api/workspace", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Missing workspace session", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Unknown_session_is_reported_as_expired()
    {
        using var http = host.CreateHttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/workspace");
        request.Headers.Add(WorkspaceApiClient.SessionHeader, "not-a-session");

        using var response = await http.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains(WorkspaceApiException.SessionExpiredTitle, await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Client_requires_a_session_before_calling_the_workspace()
    {
        var client = host.CreateClient();

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetWorkspaceAsync(Ct));
    }

    [Fact]
    public async Task Cors_preflight_allows_the_configured_origin_and_session_header()
    {
        using var http = host.CreateHttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "api/tasks/task-1");
        request.Headers.Add("Origin", DemoApiHost.AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "PUT");
        request.Headers.Add("Access-Control-Request-Headers", "content-type,x-workspace-session");

        using var response = await http.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(DemoApiHost.AllowedOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains("x-workspace-session", string.Join(',', response.Headers.GetValues("Access-Control-Allow-Headers")), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Cors_does_not_allow_other_origins()
    {
        using var http = host.CreateHttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "api/workspace");
        request.Headers.Add("Origin", "http://evil.test");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        using var response = await http.SendAsync(request, Ct);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}

public sealed class SessionLimitTests : IAsyncLifetime
{
    private readonly DemoApiHost host = new() { SessionLimit = 2 };

    public ValueTask InitializeAsync() => host.InitializeAsync();

    public ValueTask DisposeAsync() => host.DisposeAsync();

    [Fact]
    public async Task New_sessions_are_refused_when_the_store_is_full()
    {
        await host.StartSessionAsync();
        await host.StartSessionAsync();

        var error = await Assert.ThrowsAsync<WorkspaceApiException>(() => host.StartSessionAsync());

        Assert.Equal(503, error.Status);
        Assert.Equal("Too many demo sessions", error.Title);
    }
}

public sealed class UnreachableApiTests
{
    [Fact]
    public async Task Unreachable_api_reports_status_zero()
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var client = new WorkspaceApiClient(new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}/") });

        var error = await Assert.ThrowsAsync<WorkspaceApiException>(() => client.StartSessionAsync(DateTime.Now, TestContext.Current.CancellationToken));

        Assert.Equal(0, error.Status);
        Assert.False(error.IsSessionExpired);
    }
}
