using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace FluentWorkspace;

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
        Events =
        [
            new("Team stand-up", Today, new(9, 30), new(9, 45), "Teams"),
            new("API design review", Today, new(13, 0), new(14, 0), "Room 4.02"),
            new("Design critique", Today.AddDays(1), new(10, 0), new(11, 0), "Studio"),
            new("Team stand-up", Today.AddDays(1), new(9, 30), new(9, 45), "Teams"),
            new("Migration go/no-go", Today.AddDays(2), new(15, 0), new(15, 30), "Teams"),
            new("1:1 with Alex", Today.AddDays(3), new(11, 0), new(11, 30), "Café"),
            new("Sprint demo", Today.AddDays(4), new(14, 0), new(15, 0), "Town hall"),
            new("Sprint planning", Today.AddDays(7), new(10, 0), new(12, 0), "Room 4.02"),
            new("Accessibility clinic", Today.AddDays(9), new(14, 0), new(15, 0), "Teams"),
            new("Retrospective", Today.AddDays(-3), new(16, 0), new(17, 0), "Studio")
        ];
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
    public string Name { get; set; } = name;
    public DateOnly Due { get; set; } = due;
    public string Project { get; set; } = project;
    public TaskPriority Priority { get; set; } = priority;
    public string Assignee { get; set; } = assignee;
    public bool Done { get; set; }
}

public sealed record Project(string Name, int Progress, string Owner, ProjectStatus Status, DateOnly Due, string Summary);
public sealed record TeamMember(string Name, string Role, string Email, Availability Availability);
public sealed record CalendarEvent(string Title, DateOnly Date, TimeOnly Start, TimeOnly End, string Location);

public sealed record WorkspaceSettings
{
    [Required, StringLength(60)] public string DisplayName { get; set; } = "Jamie Doe";
    [Required, EmailAddress] public string Email { get; set; } = "jamie.doe@example.com";
    [Required, StringLength(30)] public string WorkspaceName { get; set; } = "Workspace";
    [Required] public string WeekStartsOn { get; set; } = nameof(DayOfWeek.Monday);
    public bool EmailDigest { get; set; } = true;
    public bool MentionAlerts { get; set; } = true;
    public bool WeeklySummary { get; set; }

    public WorkspaceSettings Copy() => this with { };
}
