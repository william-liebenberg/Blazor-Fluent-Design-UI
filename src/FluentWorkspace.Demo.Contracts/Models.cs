using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FluentWorkspace.Demo.Contracts;

// Demo-only sample content exchanged between FluentWorkspace.Demo.Api and FluentWorkspace.Demo.Wasm. Dates and times are wall-clock
// values in the browser's local time; the API never converts them.

[JsonConverter(typeof(JsonStringEnumConverter<TaskPriority>))]
public enum TaskPriority { Low, Medium, High }

[JsonConverter(typeof(JsonStringEnumConverter<ProjectStatus>))]
public enum ProjectStatus { OnTrack, AtRisk, Blocked, Completed }

[JsonConverter(typeof(JsonStringEnumConverter<Availability>))]
public enum Availability { Available, Busy, Away, Offline }

/// <summary>Values double as calendar colours 1–6.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<EventCategory>))]
public enum EventCategory { Meeting = 1, Review = 2, Operations = 3, Deadline = 4, OutOfOffice = 5, Planning = 6 }

public sealed record WorkItem(string Id, string Name, DateOnly Due, string Project, TaskPriority Priority, string Assignee, bool Done);
public sealed record Project(string Name, int Progress, string Owner, ProjectStatus Status, DateOnly Due, string Summary);
public sealed record TeamMember(string Name, string Role, string Email, Availability Availability);

/// <summary>Timed events run from Start up to End; all-day events cover the dates of Start through End. Alarm is one optional wall-clock time.</summary>
public sealed record CalendarEvent(string Id, string Title, DateTime Start, DateTime End, string Location)
{
    public bool AllDay { get; init; }
    public string? Notes { get; init; }
    public EventCategory Category { get; init; } = EventCategory.Meeting;
    public DateTime? Alarm { get; init; }
}

public sealed record WorkspaceSettings
{
    [Required, StringLength(60)] public string DisplayName { get; set; } = "William Liebenberg";
    [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "awliebenberg@outlook.com";
    [Required, StringLength(30)] public string WorkspaceName { get; set; } = "Workspace";
    [Required, AllowedValues(nameof(DayOfWeek.Monday), nameof(DayOfWeek.Sunday), nameof(DayOfWeek.Saturday))] public string WeekStartsOn { get; set; } = nameof(DayOfWeek.Monday);
    public bool EmailDigest { get; set; } = true;
    public bool MentionAlerts { get; set; } = true;
    public bool WeeklySummary { get; set; }

    public WorkspaceSettings Copy() => this with { };
}

public sealed record ActivityPoint(string Label, double Value);
public sealed record ContributionDay(DateOnly Date, double Value);

public sealed record WorkspaceInsights(
    IReadOnlyList<double> CompletionHistory,
    IReadOnlyList<double> OverdueHistory,
    IReadOnlyList<ActivityPoint> WeeklyActivity,
    IReadOnlyList<ContributionDay> Contributions);

/// <summary>Everything one demo session needs, returned by <c>GET /api/workspace</c>.</summary>
public sealed record WorkspaceSnapshot(
    string SessionId,
    DateOnly Today,
    List<WorkItem> Tasks,
    List<Project> Projects,
    List<TeamMember> Team,
    List<CalendarEvent> Events,
    WorkspaceSettings Settings,
    WorkspaceInsights Insights);

public sealed record SessionStarted(string SessionId);
