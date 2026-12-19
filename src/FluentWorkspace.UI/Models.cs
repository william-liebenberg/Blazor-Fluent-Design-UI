namespace FluentWorkspace.UI;
public sealed record WorkspaceLink(string Name, string Path, string Icon = "•");
public sealed record ProgressItem(string Name, int Value);
public sealed record ChartPoint(string Label, double Value);

/// <summary>A slice of a <see cref="Components.DonutChartCard"/>. Negative or non-finite values count as zero.</summary>
public sealed record ChartSegment(string Label, double Value);

/// <summary>A named series of values, one per axis, for <see cref="Components.RadarChartCard"/>.</summary>
public sealed record ChartSeries(string Name, IReadOnlyList<double> Values);

/// <summary>A value for one calendar day in <see cref="Components.CalendarHeatmapCard"/>. Values for the same date are added together.</summary>
public sealed record HeatmapDay(DateOnly Date, double Value);

/// <summary>An entry in <see cref="Components.TimelineCard"/>. <paramref name="When"/> is display text formatted by the consumer.</summary>
public sealed record TimelineItem(string Title, string When, string? Description = null, TimelineItemState State = TimelineItemState.Upcoming);

public enum TimelineItemState { Upcoming, Current, Completed, Attention }

/// <summary>
/// An entry in <see cref="Components.WorkspaceCalendar"/>. Times are wall-clock times in the calendar's time zone (<see cref="DateTime.Kind"/> is ignored).
/// Timed entries run from <paramref name="Start"/> up to, but not including, <paramref name="End"/>; an end before the start makes a zero-length entry,
/// which suits reminders. All-day entries cover the dates of <paramref name="Start"/> through <paramref name="End"/> inclusive and ignore the times.
/// </summary>
public sealed record CalendarEntry(string Id, string Title, DateTime Start, DateTime End)
{
    public bool AllDay { get; init; }
    public string? Location { get; init; }
    public string? Description { get; init; }

    /// <summary>1–6 picks the <c>--fw-chart-N</c> colour; anything else uses the first (accent) colour.</summary>
    public int Color { get; init; }

    /// <summary>Alarms at specific times. Each alarm fires once while the calendar is rendered interactively.</summary>
    public IReadOnlyList<CalendarAlarm> Alarms { get; init; } = [];

    /// <summary>Creates an all-day entry covering <paramref name="first"/> through <paramref name="last"/>.</summary>
    public static CalendarEntry ForDays(string id, string title, DateOnly first, DateOnly last) =>
        new(id, title, first.ToDateTime(TimeOnly.MinValue), last.ToDateTime(TimeOnly.MinValue)) { AllDay = true };
}

/// <summary>An alarm at a specific wall-clock time. <paramref name="Label"/> replaces the default "starts in …" message.</summary>
public sealed record CalendarAlarm(DateTime At, string? Label = null)
{
    /// <summary>Creates an alarm <paramref name="lead"/> before <paramref name="start"/>.</summary>
    public static CalendarAlarm Before(DateTime start, TimeSpan lead, string? label = null) => new(start - lead, label);
}

public enum CalendarView { Month, Week, Day, Agenda }

/// <summary>An empty time range picked in <see cref="Components.WorkspaceCalendar"/>. <paramref name="End"/> is exclusive for timed slots and the last date for all-day slots.</summary>
public sealed record CalendarSlot(DateTime Start, DateTime End, bool AllDay);

/// <summary>Raised by <see cref="Components.WorkspaceCalendar"/> when an alarm is due.</summary>
public sealed record CalendarAlarmNotification(CalendarEntry Entry, CalendarAlarm Alarm);
