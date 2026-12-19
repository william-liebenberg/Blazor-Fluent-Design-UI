using FluentWorkspace.Demo.Contracts;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FluentWorkspace.Demo.Api;

/// <summary>One visitor's in-memory copy of the sample workspace. Callers must hold <see cref="Gate"/> while reading or changing it.</summary>
internal sealed class WorkspaceSession
{
    public const int MaxItems = 500;

    public WorkspaceSession(string id, DateTime localNow)
    {
        Id = id;
        Today = DateOnly.FromDateTime(localNow);
        Tasks = SampleData.Tasks(Today);
        Projects = SampleData.Projects(Today);
        Team = SampleData.Team();
        Events = SampleData.Events(Today, localNow);
        Insights = SampleData.Insights(Today);
        nextTask = Tasks.Count;
    }

    private int nextTask;

    public Lock Gate { get; } = new();
    public string Id { get; }
    public DateOnly Today { get; }
    public List<WorkItem> Tasks { get; }
    public List<Project> Projects { get; }
    public List<TeamMember> Team { get; }
    public List<CalendarEvent> Events { get; }
    public WorkspaceSettings Settings { get; set; } = new();
    public WorkspaceInsights Insights { get; }

    public string NextTaskId() => $"task-{++nextTask}";

    public WorkspaceSnapshot Snapshot() => new(Id, Today, [.. Tasks], [.. Projects], [.. Team], [.. Events], Settings.Copy(), Insights);
}

internal sealed class SessionOptions
{
    public int Limit { get; set; } = 1000;
    public int IdleMinutes { get; set; } = 30;
}

/// <summary>Keeps sessions in a size-limited memory cache with sliding expiry, so abandoned demos are dropped.</summary>
internal sealed class SessionStore(IMemoryCache cache, IOptions<SessionOptions> options)
{
    private static string Key(string id) => "workspace-session:" + id;

    /// <summary>Returns null when the cache is full.</summary>
    public WorkspaceSession? Create(DateTime localNow)
    {
        var session = new WorkspaceSession(Guid.NewGuid().ToString("N"), localNow);
        cache.Set(Key(session.Id), session, new MemoryCacheEntryOptions { Size = 1, SlidingExpiration = TimeSpan.FromMinutes(options.Value.IdleMinutes) });
        return Find(session.Id);
    }

    public WorkspaceSession? Find(string id) => cache.TryGetValue(Key(id), out WorkspaceSession? session) ? session : null;
}
