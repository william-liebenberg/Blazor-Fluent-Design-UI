using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FluentWorkspace.Demo.Contracts;

/// <summary>Typed client for the demo Web API. Every call after <see cref="StartSessionAsync"/> sends the session header.</summary>
public sealed class WorkspaceApiClient(HttpClient http)
{
    public const string SessionHeader = "X-Workspace-Session";

    public string? SessionId { get; private set; }

    public async Task<string> StartSessionAsync(DateTime localNow, CancellationToken cancellationToken = default)
    {
        var started = await SendAsync<SessionStarted>(HttpMethod.Post, "api/sessions", new StartSessionRequest { LocalNow = Local(localNow) }, cancellationToken, requireSession: false);
        SessionId = started.SessionId;
        return started.SessionId;
    }

    public Task<WorkspaceSnapshot> GetWorkspaceAsync(CancellationToken cancellationToken = default) =>
        SendAsync<WorkspaceSnapshot>(HttpMethod.Get, "api/workspace", null, cancellationToken);

    public Task<WorkItem> AddTaskAsync(NewTaskRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<WorkItem>(HttpMethod.Post, "api/tasks", request, cancellationToken);

    public Task<WorkItem> SetTaskDoneAsync(string id, bool done, CancellationToken cancellationToken = default) =>
        SendAsync<WorkItem>(HttpMethod.Put, $"api/tasks/{Uri.EscapeDataString(id)}/done", new TaskCompletionRequest(done), cancellationToken);

    /// <summary>Creates or replaces a task with a known id, optionally at a list position. Used to undo a delete.</summary>
    public Task<WorkItem> RestoreTaskAsync(WorkItem task, int? position = null, CancellationToken cancellationToken = default) =>
        SendAsync<WorkItem>(HttpMethod.Put, $"api/tasks/{Uri.EscapeDataString(task.Id)}{(position is { } p ? $"?position={p}" : "")}", task, cancellationToken);

    public Task DeleteTaskAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<object?>(HttpMethod.Delete, $"api/tasks/{Uri.EscapeDataString(id)}", null, cancellationToken);

    public Task<Project> AddProjectAsync(NewProjectRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<Project>(HttpMethod.Post, "api/projects", request, cancellationToken);

    public Task<TeamMember> AddMemberAsync(NewMemberRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<TeamMember>(HttpMethod.Post, "api/team", request, cancellationToken);

    public Task<CalendarEvent> AddEventAsync(CalendarEventRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<CalendarEvent>(HttpMethod.Post, "api/events", Local(request), cancellationToken);

    public Task<CalendarEvent> UpdateEventAsync(string id, CalendarEventRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<CalendarEvent>(HttpMethod.Put, $"api/events/{Uri.EscapeDataString(id)}", Local(request), cancellationToken);

    public Task DeleteEventAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<object?>(HttpMethod.Delete, $"api/events/{Uri.EscapeDataString(id)}", null, cancellationToken);

    public Task<WorkspaceSettings> SaveSettingsAsync(WorkspaceSettings settings, CancellationToken cancellationToken = default) =>
        SendAsync<WorkspaceSettings>(HttpMethod.Put, "api/settings", settings, cancellationToken);

    // Wall-clock values are sent without an offset so neither side shifts them by a time zone.
    private static DateTime Local(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
    private static DateTime? Local(DateTime? value) => value is { } v ? Local(v) : null;
    private static CalendarEventRequest Local(CalendarEventRequest request) =>
        request with { Start = Local(request.Start), End = Local(request.End), Alarm = Local(request.Alarm) };

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken cancellationToken, bool requireSession = true)
    {
        if (requireSession && SessionId is null) throw new InvalidOperationException("Start a session before calling the workspace API.");
        using var request = new HttpRequestMessage(method, path);
        if (requireSession) request.Headers.Add(SessionHeader, SessionId);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType());

        HttpResponseMessage response;
        try { response = await http.SendAsync(request, cancellationToken); }
        catch (HttpRequestException e) { throw Unreachable(e); }
        catch (TaskCanceledException e) when (!cancellationToken.IsCancellationRequested) { throw Unreachable(e); }

        using (response)
        {
            if (!response.IsSuccessStatusCode) throw await ProblemAsync(response, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object)) return default!;
            try
            {
                return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
                    ?? throw new WorkspaceApiException(500, "The workspace API returned an empty response.");
            }
            catch (JsonException e) { throw new WorkspaceApiException(500, "The workspace API returned an unexpected response.", e.Message); }
        }
    }

    private static WorkspaceApiException Unreachable(Exception inner) =>
        new(0, "Couldn't reach the workspace API.", "Check that FluentWorkspace.Demo.Api is running and allows this origin.", inner: inner);

    private static async Task<WorkspaceApiException> ProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>(cancellationToken);
            if (problem?.Title is { Length: > 0 } title) return new(status, title, problem.Detail, problem.Errors);
        }
        catch (JsonException) { }
        catch (NotSupportedException) { }
        return new(status, $"The workspace API returned {status} {response.ReasonPhrase}.");
    }

    private sealed record Problem(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
}

/// <summary>A failed workspace API call. Status 0 means the API could not be reached.</summary>
public sealed class WorkspaceApiException(int status, string title, string? detail = null, IReadOnlyDictionary<string, string[]>? errors = null, Exception? inner = null)
    : Exception(detail is null ? title : $"{title} {detail}", inner)
{
    public int Status { get; } = status;
    public string Title { get; } = title;
    public string? Detail { get; } = detail;
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors ?? new Dictionary<string, string[]>();
    public bool IsSessionExpired => Status == 404 && Title == SessionExpiredTitle;

    public const string SessionExpiredTitle = "Workspace session expired";

    /// <summary>The first validation message, or the detail, or the title.</summary>
    public string Summary => Errors.Values.SelectMany(m => m).FirstOrDefault() ?? Detail ?? Title;
}
