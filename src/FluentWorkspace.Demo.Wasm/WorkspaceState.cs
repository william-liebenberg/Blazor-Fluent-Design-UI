using System.Globalization;
using FluentWorkspace.Demo.Contracts;

namespace FluentWorkspace.Demo.Wasm;

public enum LoadStatus { Loading, Ready, Failed }

/// <summary>
/// Client-side cache of the demo workspace served by FluentWorkspace.Demo.Api. Changes are sent to the API first and applied locally
/// only when it succeeds (task completion is applied optimistically and rolled back on failure). Mirrors the computed members of the
/// Interactive Server demo's state so the pages read the same way.
/// </summary>
public sealed class WorkspaceState(WorkspaceApiClient api)
{
    private static readonly WorkspaceInsights NoInsights = new([], [], [], []);
    private readonly List<WorkItem> tasks = [];
    private readonly List<Project> projects = [];
    private readonly List<TeamMember> team = [];
    private readonly List<CalendarEvent> events = [];
    private Task? loading;
    private bool sessionExpired;

    public event Action? Changed;
    public LoadStatus Status { get; private set; } = LoadStatus.Loading;
    public string? LoadError { get; private set; }
    public DateOnly Today { get; private set; } = DateOnly.FromDateTime(DateTime.Today);
    public IReadOnlyList<WorkItem> Tasks => tasks;
    public IReadOnlyList<Project> Projects => projects;
    public IReadOnlyList<TeamMember> Team => team;
    public IReadOnlyList<CalendarEvent> Events => events;
    public WorkspaceSettings Settings { get; private set; } = new();
    public WorkspaceInsights Insights { get; private set; } = NoInsights;

    public int Open => tasks.Count(t => !t.Done);
    public int Overdue => tasks.Count(t => !t.Done && t.Due < Today);
    public int Completion => tasks.Count == 0 ? 0 : (int)Math.Round(100d * tasks.Count(t => t.Done) / tasks.Count);
    public string FirstName => Settings.DisplayName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "there";

    public int OpenTasksFor(Project project) => tasks.Count(t => !t.Done && t.Project == project.Name);
    public int OpenTasksFor(TeamMember member) => tasks.Count(t => !t.Done && t.Assignee == member.Name);

    public string DueLabel(DateOnly due) => (due.DayNumber - Today.DayNumber) switch
    {
        0 => "Today",
        1 => "Tomorrow",
        < 0 => "Overdue · " + due.ToString("d MMM", CultureInfo.CurrentCulture),
        < 7 => due.ToString("dddd", CultureInfo.CurrentCulture),
        _ => due.ToString("d MMM", CultureInfo.CurrentCulture)
    };

    public Task EnsureLoadedAsync() => loading ??= LoadAsync();

    public Task RetryAsync() => loading = LoadAsync();

    private async Task LoadAsync()
    {
        Status = LoadStatus.Loading;
        LoadError = null;
        Changed?.Invoke();
        try
        {
            if (api.SessionId is null || sessionExpired) await api.StartSessionAsync(DateTime.Now);
            sessionExpired = false;
            var snapshot = await api.GetWorkspaceAsync();
            Today = snapshot.Today;
            Replace(tasks, snapshot.Tasks);
            Replace(projects, snapshot.Projects);
            Replace(team, snapshot.Team);
            Replace(events, snapshot.Events);
            Settings = snapshot.Settings;
            Insights = snapshot.Insights;
            Status = LoadStatus.Ready;
        }
        catch (WorkspaceApiException e)
        {
            sessionExpired |= e.IsSessionExpired;
            LoadError = e.Summary;
            Status = LoadStatus.Failed;
        }
        Changed?.Invoke();
    }

    public async Task<WorkItem> AddTaskAsync(NewTaskRequest request)
    {
        var task = await Call(() => api.AddTaskAsync(request));
        tasks.Add(task);
        Changed?.Invoke();
        return task;
    }

    /// <summary>Applies the change immediately so checkboxes respond at once, and restores the previous value if the API rejects it.</summary>
    public async Task SetDoneAsync(WorkItem task, bool done)
    {
        var before = tasks.FirstOrDefault(t => t.Id == task.Id);
        if (before is null || before.Done == done) return;
        Swap(task.Id, before with { Done = done });
        try
        {
            Swap(task.Id, await Call(() => api.SetTaskDoneAsync(task.Id, done)));
        }
        catch
        {
            Swap(task.Id, before);
            throw;
        }
    }

    /// <summary>Deletes a task and returns its former position, for undo.</summary>
    public async Task<int> DeleteTaskAsync(WorkItem task)
    {
        await Call(() => api.DeleteTaskAsync(task.Id));
        var index = tasks.FindIndex(t => t.Id == task.Id);
        if (index >= 0) tasks.RemoveAt(index);
        Changed?.Invoke();
        return index;
    }

    public async Task RestoreTaskAsync(WorkItem task, int index)
    {
        var restored = await Call(() => api.RestoreTaskAsync(task, index));
        var existing = tasks.FindIndex(t => t.Id == restored.Id);
        if (existing >= 0) tasks[existing] = restored;
        else tasks.Insert(Math.Clamp(index, 0, tasks.Count), restored);
        Changed?.Invoke();
    }

    public async Task<Project> AddProjectAsync(NewProjectRequest request)
    {
        var project = await Call(() => api.AddProjectAsync(request));
        projects.Add(project);
        Changed?.Invoke();
        return project;
    }

    public async Task<TeamMember> AddMemberAsync(NewMemberRequest request)
    {
        var member = await Call(() => api.AddMemberAsync(request));
        team.Add(member);
        Changed?.Invoke();
        return member;
    }

    /// <summary>Adds an event when <paramref name="id"/> is null, otherwise replaces it.</summary>
    public async Task<CalendarEvent> SaveEventAsync(string? id, CalendarEventRequest request)
    {
        var saved = await Call(() => id is null ? api.AddEventAsync(request) : api.UpdateEventAsync(id, request));
        var index = events.FindIndex(e => e.Id == saved.Id);
        if (index >= 0) events[index] = saved;
        else events.Add(saved);
        Changed?.Invoke();
        return saved;
    }

    public async Task DeleteEventAsync(string id)
    {
        await Call(() => api.DeleteEventAsync(id));
        events.RemoveAll(e => e.Id == id);
        Changed?.Invoke();
    }

    public async Task SaveSettingsAsync(WorkspaceSettings settings)
    {
        Settings = await Call(() => api.SaveSettingsAsync(settings));
        Changed?.Invoke();
    }

    private void Swap(string id, WorkItem value)
    {
        var index = tasks.FindIndex(t => t.Id == id);
        if (index < 0) return;
        tasks[index] = value;
        Changed?.Invoke();
    }

    // An expired session can't be recovered page by page: switch the layout to its error state, which offers a fresh session.
    private async Task<T> Call<T>(Func<Task<T>> request)
    {
        try { return await request(); }
        catch (WorkspaceApiException e) when (e.IsSessionExpired)
        {
            sessionExpired = true;
            LoadError = e.Summary;
            Status = LoadStatus.Failed;
            Changed?.Invoke();
            throw;
        }
    }

    private async Task Call(Func<Task> request) => await Call(async () => { await request(); return true; });

    private static void Replace<T>(List<T> target, IEnumerable<T> source)
    {
        target.Clear();
        target.AddRange(source);
    }
}
