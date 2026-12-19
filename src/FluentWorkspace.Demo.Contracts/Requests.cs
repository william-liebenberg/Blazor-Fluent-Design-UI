using System.ComponentModel.DataAnnotations;

namespace FluentWorkspace.Demo.Contracts;

/// <summary>Starts a demo session. LocalNow is the browser's wall-clock time and anchors the sample dates.</summary>
public sealed record StartSessionRequest
{
    [Required] public DateTime? LocalNow { get; init; }
}

public sealed record NewTaskRequest
{
    [Required, StringLength(120, MinimumLength = 1)] public string Name { get; init; } = "";
    [Required] public DateOnly? Due { get; init; }
    [Required, StringLength(60)] public string Project { get; init; } = "General";
    [EnumDataType(typeof(TaskPriority))] public TaskPriority Priority { get; init; } = TaskPriority.Medium;
    [Required, StringLength(60)] public string Assignee { get; init; } = "Jamie Doe";
}

public sealed record TaskCompletionRequest(bool Done);

public sealed record NewProjectRequest
{
    [Required, StringLength(60, MinimumLength = 1)] public string Name { get; init; } = "";
    [Required, StringLength(60)] public string Owner { get; init; } = "";
    [Required] public DateOnly? Due { get; init; }
    [StringLength(160)] public string? Summary { get; init; }
}

public sealed record NewMemberRequest
{
    [Required, StringLength(60, MinimumLength = 1)] public string Name { get; init; } = "";
    [Required, StringLength(40)] public string Role { get; init; } = "";
    [Required, EmailAddress, StringLength(100)] public string Email { get; init; } = "";
}

public sealed record CalendarEventRequest
{
    [Required, StringLength(80, MinimumLength = 1)] public string Title { get; init; } = "";
    [Required] public DateTime? Start { get; init; }
    [Required] public DateTime? End { get; init; }
    [StringLength(60)] public string? Location { get; init; }
    public bool AllDay { get; init; }
    [StringLength(400)] public string? Notes { get; init; }
    [EnumDataType(typeof(EventCategory))] public EventCategory Category { get; init; } = EventCategory.Meeting;
    public DateTime? Alarm { get; init; }
}
