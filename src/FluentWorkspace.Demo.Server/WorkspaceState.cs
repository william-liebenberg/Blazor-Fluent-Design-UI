using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace FluentWorkspace.Demo.Server;

// Demo-only, in-memory state scoped to a Blazor circuit (reset on reload). All content is sample data; nothing is persisted.
public sealed class WorkspaceState
{
    public WorkspaceState()
    {
        Today = DateOnly.FromDateTime(DateTime.Today);
        Projects =
        [
            new("Platform v2", 78, "Jamie Doe", ProjectStatus.OnTrack, Today.AddDays(21), "Modernise the core API and roll out the new tenant model."),
            new("Design system", 54, "Alex Morgan", ProjectStatus.AtRisk, Today.AddDays(35), "Unify tokens, components and documentation across products."),
            new("Cloud migration", 92, "Sam Taylor", ProjectStatus.OnTrack, Today.AddDays(7), "Move remaining workloads from the data centre to Azure."),
            new("Mobile onboarding", 31, "Priya Shah", ProjectStatus.Blocked, Today.AddDays(49), "Redesign first-run onboarding for iOS and Android.")
        ];
        Tasks =
        [
            new("Review API design", Today, "Platform v2", TaskPriority.High, "Jamie Doe"),
            new("Update architecture diagram", Today, "Platform v2", TaskPriority.Medium, "Sam Taylor"),
            new("Prepare sprint demo", Today.AddDays(2), "Design system", TaskPriority.Medium, "Alex Morgan"),
            new("Review pull requests", Today.AddDays(3), "Platform v2", TaskPriority.Low, "Jamie Doe"),
            new("Audit colour contrast", Today.AddDays(4), "Design system", TaskPriority.High, "Alex Morgan"),
            new("Migrate staging database", Today.AddDays(6), "Cloud migration", TaskPriority.High, "Sam Taylor"),
            new("Confirm push notification copy", Today.AddDays(-1), "Mobile onboarding", TaskPriority.Medium, "Priya Shah"),
            new("Publish release notes", Today.AddDays(-1), "Platform v2", TaskPriority.Low, "Jamie Doe") { Done = true },
            new("Update DNS runbook", Today.AddDays(-2), "Cloud migration", TaskPriority.Medium, "Sam Taylor") { Done = true }
        ];
        Team =
        [
            new("Jamie Doe", "Product lead", "jamie.doe@example.com", Availability.Available),
            new("Alex Morgan", "Design lead", "alex.morgan@example.com", Availability.Busy),
            new("Sam Taylor", "Platform engineer", "sam.taylor@example.com", Availability.Available),
            new("Priya Shah", "Mobile engineer", "priya.shah@example.com", Availability.Away),
            new("Chris Lee", "Quality engineer", "chris.lee@example.com", Availability.Offline)
        ];
        Events = SampleEvents(Today, DateTime.Now);
    }

    private static List<CalendarEvent> SampleEvents(DateOnly today, DateTime now)
    {
        var midnight = today.ToDateTime(TimeOnly.MinValue);
        DateTime At(int day, double hour) => midnight.AddDays(day).AddHours(hour);
        CalendarEvent Days(string id, string title, int first, int last, EventCategory category, string location) =>
            new(id, title, At(first, 0), At(last, 0), location) { AllDay = true, Category = category };

        var soon = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute)).AddMinutes(2);
        List<CalendarEvent> events =
        [
            Days("sprint-42", "Sprint 42", -3, 10, EventCategory.Planning, "Platform v2") with { Notes = "Two-week sprint: tenant model, API review follow-ups and the production cut-over." },
            Days("conference", "Fluent Dev Conference", 7, 9, EventCategory.OutOfOffice, "Melbourne") with { Notes = "Alex and Jamie are speaking on day two.", Alarm = At(6, 17) },
            Days("holiday", "Public holiday", 11, 11, EventCategory.OutOfOffice, "Office closed"),
            Days("leave-alex", "Annual leave · Alex", 14, 20, EventCategory.OutOfOffice, "Out of office"),
            new("on-call", "On-call rotation · Sam", At(-2, 8), At(5, 8), "Pager") { Category = EventCategory.Operations, Notes = "Hand over in the operations channel at 8:00." },
            new("retro", "Retrospective", At(-3, 16), At(-3, 17), "Studio") { Category = EventCategory.Meeting },
            new("api-review", "API design review", At(0, 13), At(0, 14), "Room 4.02") { Category = EventCategory.Review, Alarm = At(0, 12.75), Notes = "Bring the tenant model proposal and open questions." },
            new("arch-sync", "Architecture sync", At(0, 13.5), At(0, 14.5), "Teams") { Category = EventCategory.Meeting },
            new("stretch", "Stretch break", soon, soon, "Wherever you are") { Category = EventCategory.Deadline, Alarm = soon, Notes = "A zero-length reminder with an alarm two minutes after the session started." },
            new("critique", "Design critique", At(1, 10), At(1, 11), "Studio") { Category = EventCategory.Review },
            new("workshop", "Architecture workshop", At(1, 13), At(1, 17), "Room 4.02") { Category = EventCategory.Review, Notes = "Half-day workshop on multi-tenant data isolation." },
            new("go-no-go", "Migration go/no-go", At(2, 15), At(2, 15.5), "Teams") { Category = EventCategory.Operations, Alarm = At(2, 14.75) },
            new("cutover", "Production cut-over", At(2, 22), At(3, 2), "Operations bridge") { Category = EventCategory.Operations, Alarm = At(2, 21), Notes = "Overnight change window. Rollback decision at 01:30." },
            new("one-on-one", "1:1 with Alex", At(3, 11), At(3, 11.5), "Café") { Category = EventCategory.Meeting },
            new("sprint-demo", "Sprint demo", At(4, 14), At(4, 15), "Town hall") { Category = EventCategory.Meeting, Alarm = At(4, 13.5) },
            new("planning", "Sprint planning", At(10, 10), At(10, 12), "Room 4.02") { Category = EventCategory.Planning },
            new("a11y-clinic", "Accessibility clinic", At(12, 14), At(12, 15), "Teams") { Category = EventCategory.Review }
        ];
        for (var day = -7; day <= 21; day++)
        {
            if (midnight.AddDays(day).DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            events.Add(new($"standup-{day}", "Team stand-up", At(day, 9.5), At(day, 9.75), "Teams") { Category = EventCategory.Meeting });
        }
        return events;
    }

    public event Action? Changed;
    public DateOnly Today { get; }
    public List<WorkItem> Tasks { get; }
    public List<Project> Projects { get; }
    public List<TeamMember> Team { get; }
    public List<CalendarEvent> Events { get; }
    public WorkspaceSettings Settings { get; private set; } = new();

    public int Open => Tasks.Count(t => !t.Done);
    public int Overdue => Tasks.Count(t => !t.Done && t.Due < Today);
    public int Completion => Tasks.Count == 0 ? 0 : (int)Math.Round(100d * Tasks.Count(t => t.Done) / Tasks.Count);
    public string FirstName => Settings.DisplayName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "there";

    public int OpenTasksFor(Project project) => Tasks.Count(t => !t.Done && t.Project == project.Name);
    public int OpenTasksFor(TeamMember member) => Tasks.Count(t => !t.Done && t.Assignee == member.Name);

    public void SaveSettings(WorkspaceSettings settings)
    {
        Settings = settings.Copy();
        NotifyChanged();
    }

    public void NotifyChanged() => Changed?.Invoke();

    public string DueLabel(DateOnly due) => (due.DayNumber - Today.DayNumber) switch
    {
        0 => "Today",
        1 => "Tomorrow",
        < 0 => "Overdue · " + due.ToString("d MMM", CultureInfo.CurrentCulture),
        < 7 => due.ToString("dddd", CultureInfo.CurrentCulture),
        _ => due.ToString("d MMM", CultureInfo.CurrentCulture)
    };
}

public enum TaskPriority { Low, Medium, High }
public enum ProjectStatus { OnTrack, AtRisk, Blocked, Completed }
public enum Availability { Available, Busy, Away, Offline }

public sealed class WorkItem(string name, DateOnly due, string project = "General", TaskPriority priority = TaskPriority.Medium, string assignee = "Jamie Doe")
{
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = name;
    public DateOnly Due { get; set; } = due;
    public string Project { get; set; } = project;
    public TaskPriority Priority { get; set; } = priority;
    public string Assignee { get; set; } = assignee;
    public bool Done { get; set; }
}

public sealed record Project(string Name, int Progress, string Owner, ProjectStatus Status, DateOnly Due, string Summary);
public sealed record TeamMember(string Name, string Role, string Email, Availability Availability);
/// <summary>Demo event. Timed events run from Start up to End; all-day events cover the dates of Start through End. Alarm is one optional wall-clock time.</summary>
public sealed record CalendarEvent(string Id, string Title, DateTime Start, DateTime End, string Location)
{
    public bool AllDay { get; init; }
    public string? Notes { get; init; }
    public EventCategory Category { get; init; } = EventCategory.Meeting;
    public DateTime? Alarm { get; init; }
}

/// <summary>Values double as calendar colours 1–6.</summary>
public enum EventCategory { Meeting = 1, Review = 2, Operations = 3, Deadline = 4, OutOfOffice = 5, Planning = 6 }

public sealed record WorkspaceSettings
{
    [Required, StringLength(60)] public string DisplayName { get; set; } = "William Liebenberg";
    [Required, EmailAddress] public string Email { get; set; } = "awliebenberg@outlook.com";
    [Required, StringLength(30)] public string WorkspaceName { get; set; } = "Workspace";
    [Required] public string WeekStartsOn { get; set; } = nameof(DayOfWeek.Monday);
    public bool EmailDigest { get; set; } = true;
    public bool MentionAlerts { get; set; } = true;
    public bool WeeklySummary { get; set; }

    public WorkspaceSettings Copy() => this with { };
}
