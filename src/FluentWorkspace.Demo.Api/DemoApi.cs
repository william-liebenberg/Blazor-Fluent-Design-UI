using System.ComponentModel.DataAnnotations;
using FluentWorkspace.Demo.Contracts;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FluentWorkspace.Demo.Api;

/// <summary>
/// Demo Web API for FluentWorkspace.Demo.Wasm. Each browser session gets its own in-memory copy of the sample workspace; nothing is
/// persisted and there is no authentication, so never expose it as a real service.
/// </summary>
public static class DemoApi
{
    public const string CorsPolicy = "workspace-demo";
    private static readonly TimeSpan MaxClockSkew = TimeSpan.FromHours(15);

    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);

        builder.Services.AddProblemDetails();
        builder.Services.Configure<SessionOptions>(builder.Configuration.GetSection("Sessions"));
        builder.Services.AddSingleton<IMemoryCache>(sp => new MemoryCache(new MemoryCacheOptions { SizeLimit = sp.GetRequiredService<IOptions<SessionOptions>>().Value.Limit }));
        builder.Services.AddSingleton<SessionStore>();
        builder.Services.AddSingleton(TimeProvider.System);
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        builder.Services.AddCors(cors => cors.AddPolicy(CorsPolicy, policy => policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseCors(CorsPolicy);

        app.MapGet("/", () => Results.Ok(new
        {
            name = "FluentWorkspace demo API",
            description = "Serves per-session in-memory sample data to FluentWorkspace.Demo.Wasm. Start with POST /api/sessions.",
            sessionHeader = WorkspaceApiClient.SessionHeader
        }));

        app.MapPost("/api/sessions", StartSession);

        var api = app.MapGroup("/api").AddEndpointFilter(RequireSession);
        api.MapGet("/workspace", (HttpContext http) => Locked(http, s => Results.Ok(s.Snapshot())));
        api.MapPost("/tasks", AddTask);
        api.MapPut("/tasks/{id}/done", SetTaskDone);
        api.MapPut("/tasks/{id}", RestoreTask);
        api.MapDelete("/tasks/{id}", (HttpContext http, string id) => Locked(http, s =>
            s.Tasks.RemoveAll(t => t.Id == id) > 0 ? Results.NoContent() : NotFound("Task not found", id)));
        api.MapPost("/projects", AddProject);
        api.MapPost("/team", AddMember);
        api.MapPost("/events", (HttpContext http, CalendarEventRequest request) => SaveEvent(http, null, request));
        api.MapPut("/events/{id}", (HttpContext http, string id, CalendarEventRequest request) => SaveEvent(http, id, request));
        api.MapDelete("/events/{id}", (HttpContext http, string id) => Locked(http, s =>
            s.Events.RemoveAll(e => e.Id == id) > 0 ? Results.NoContent() : NotFound("Event not found", id)));
        api.MapPut("/settings", SaveSettings);
        return app;
    }

    private static IResult StartSession(StartSessionRequest request, SessionStore store, TimeProvider time)
    {
        if (Invalid(request) is { } errors) return Results.ValidationProblem(errors);
        var localNow = DateTime.SpecifyKind(request.LocalNow!.Value, DateTimeKind.Unspecified);
        if ((localNow - time.GetUtcNow().UtcDateTime).Duration() > MaxClockSkew)
            return Results.ValidationProblem(new Dictionary<string, string[]> { [nameof(request.LocalNow)] = ["The local time is too far from the current time."] });
        var session = store.Create(localNow);
        return session is null
            ? Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Too many demo sessions", detail: "Try again in a few minutes.")
            : Results.Created("/api/workspace", new SessionStarted(session.Id));
    }

    private static async ValueTask<object?> RequireSession(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var id = http.Request.Headers[WorkspaceApiClient.SessionHeader].ToString();
        if (string.IsNullOrWhiteSpace(id))
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Missing workspace session", detail: $"Send the {WorkspaceApiClient.SessionHeader} header returned by POST /api/sessions.");
        if (http.RequestServices.GetRequiredService<SessionStore>().Find(id) is not { } session)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: WorkspaceApiException.SessionExpiredTitle, detail: "Demo sessions end after 30 idle minutes. Reload to start again.");
        http.Items[typeof(WorkspaceSession)] = session;
        return await next(context);
    }

    private static IResult Locked(HttpContext http, Func<WorkspaceSession, IResult> action)
    {
        var session = (WorkspaceSession)http.Items[typeof(WorkspaceSession)]!;
        lock (session.Gate) return action(session);
    }

    private static IResult AddTask(HttpContext http, NewTaskRequest request) => Locked(http, s =>
    {
        var errors = Invalid(request) ?? new();
        if (request.Due < s.Today) errors[nameof(request.Due)] = ["The due date can't be in the past."];
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        if (s.Tasks.Count >= WorkspaceSession.MaxItems) return LimitReached("tasks");
        var task = new WorkItem(s.NextTaskId(), request.Name.Trim(), request.Due!.Value, request.Project.Trim(), request.Priority, request.Assignee.Trim(), false);
        s.Tasks.Add(task);
        return Results.Created($"/api/tasks/{task.Id}", task);
    });

    private static IResult SetTaskDone(HttpContext http, string id, TaskCompletionRequest request) => Locked(http, s =>
    {
        var index = s.Tasks.FindIndex(t => t.Id == id);
        if (index < 0) return NotFound("Task not found", id);
        s.Tasks[index] = s.Tasks[index] with { Done = request.Done };
        return Results.Ok(s.Tasks[index]);
    });

    // Creates or replaces a task with a known id, used to undo a delete. Past due dates are allowed so overdue tasks can be restored.
    private static IResult RestoreTask(HttpContext http, string id, WorkItem task, int? position) => Locked(http, s =>
    {
        var errors = Invalid(new NewTaskRequest { Name = task.Name, Due = task.Due, Project = task.Project, Priority = task.Priority, Assignee = task.Assignee }) ?? new();
        if (task.Id != id) errors[nameof(task.Id)] = ["The task id must match the URL."];
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var restored = task with { Name = task.Name.Trim() };
        var index = s.Tasks.FindIndex(t => t.Id == id);
        if (index >= 0)
        {
            s.Tasks[index] = restored;
            return Results.Ok(restored);
        }
        if (s.Tasks.Count >= WorkspaceSession.MaxItems) return LimitReached("tasks");
        s.Tasks.Insert(Math.Clamp(position ?? s.Tasks.Count, 0, s.Tasks.Count), restored);
        return Results.Created($"/api/tasks/{id}", restored);
    });

    private static IResult AddProject(HttpContext http, NewProjectRequest request) => Locked(http, s =>
    {
        var errors = Invalid(request) ?? new();
        if (request.Due <= s.Today) errors[nameof(request.Due)] = ["The target date must be in the future."];
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var name = request.Name.Trim();
        if (s.Projects.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Project not created", detail: $"A project named “{name}” already exists. Choose a different name.");
        if (s.Projects.Count >= WorkspaceSession.MaxItems) return LimitReached("projects");
        var project = new Project(name, 0, request.Owner.Trim(), ProjectStatus.OnTrack, request.Due!.Value, string.IsNullOrWhiteSpace(request.Summary) ? "No summary yet." : request.Summary.Trim());
        s.Projects.Add(project);
        return Results.Created("/api/workspace", project);
    });

    private static IResult AddMember(HttpContext http, NewMemberRequest request) => Locked(http, s =>
    {
        if (Invalid(request) is { } errors) return Results.ValidationProblem(errors);
        var email = request.Email.Trim();
        if (s.Team.Any(m => string.Equals(m.Email, email, StringComparison.OrdinalIgnoreCase)))
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Member not added", detail: $"{email} is already a member of this workspace.");
        if (s.Team.Count >= WorkspaceSession.MaxItems) return LimitReached("members");
        var member = new TeamMember(request.Name.Trim(), request.Role.Trim(), email, Availability.Offline);
        s.Team.Add(member);
        return Results.Created("/api/workspace", member);
    });

    private static IResult SaveEvent(HttpContext http, string? id, CalendarEventRequest request) => Locked(http, s =>
    {
        var errors = Invalid(request) ?? new();
        if (request.End < request.Start) errors[nameof(request.End)] = ["The event can't end before it starts."];
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var index = id is null ? -1 : s.Events.FindIndex(e => e.Id == id);
        if (id is not null && index < 0) return NotFound("Event not found", id);
        if (index < 0 && s.Events.Count >= WorkspaceSession.MaxItems) return LimitReached("events");

        DateTime Wall(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        var start = Wall(request.Start!.Value);
        var end = Wall(request.End!.Value);
        var item = new CalendarEvent(id ?? $"event-{Guid.NewGuid():N}", request.Title.Trim(), request.AllDay ? start.Date : start, request.AllDay ? end.Date : end,
            string.IsNullOrWhiteSpace(request.Location) ? "No location" : request.Location.Trim())
        {
            AllDay = request.AllDay,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            Category = request.Category,
            Alarm = request.Alarm is { } alarm ? Wall(alarm) : null
        };
        if (index >= 0)
        {
            s.Events[index] = item;
            return Results.Ok(item);
        }
        s.Events.Add(item);
        return Results.Created($"/api/events/{item.Id}", item);
    });

    private static IResult SaveSettings(HttpContext http, WorkspaceSettings settings) => Locked(http, s =>
    {
        var trimmed = settings with { DisplayName = settings.DisplayName?.Trim() ?? "", Email = settings.Email?.Trim() ?? "", WorkspaceName = settings.WorkspaceName?.Trim() ?? "" };
        if (Invalid(trimmed) is { } errors) return Results.ValidationProblem(errors);
        s.Settings = trimmed;
        return Results.Ok(trimmed.Copy());
    });

    private static Dictionary<string, string[]>? Invalid(object model)
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true)) return null;
        return results.SelectMany(r => r.MemberNames.DefaultIfEmpty(""), (r, member) => (member, message: r.ErrorMessage ?? "Invalid value."))
            .GroupBy(x => x.member)
            .ToDictionary(g => g.Key, g => g.Select(x => x.message).ToArray());
    }

    private static IResult NotFound(string title, string id) =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: title, detail: $"Nothing with id “{id}” exists in this session.");

    private static IResult LimitReached(string what) =>
        Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Demo limit reached", detail: $"This demo session holds at most {WorkspaceSession.MaxItems} {what}.");
}
