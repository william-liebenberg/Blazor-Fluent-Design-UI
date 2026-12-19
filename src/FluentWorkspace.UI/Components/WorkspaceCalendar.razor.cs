using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace FluentWorkspace.UI.Components;

/// <summary>
/// Month, week, day and agenda calendar for timed, multi-day and all-day entries, with alarms at specific times.
/// The consumer owns the entries; the calendar only raises callbacks.
/// </summary>
public partial class WorkspaceCalendar : IDisposable
{
    private static readonly CalendarView[] AllViews = [CalendarView.Month, CalendarView.Week, CalendarView.Day, CalendarView.Agenda];
    private static readonly TimeSpan MinBlock = TimeSpan.FromMinutes(20);
    private const int MaxFired = 5;

    private readonly string _id = $"fw-cal-{Guid.NewGuid():N}";
    private readonly List<CalendarAlarmNotification> _fired = [];
    private readonly List<CalendarAlarmNotification> _snoozed = [];
    private readonly HashSet<string> _done = [];

    private TimeProvider _clock = TimeProvider.System;
    private ITimer? _timer;
    private bool _started, _disposed, _focusDetails, _focusTitle;
    private DateTime _lastCheck, _now;
    private DateOnly _today, _date;
    private CalendarView _view;
    private CalendarView? _lastView;
    private DateOnly? _lastDate;
    private bool _dateReceived;
    private DayOfWeek _firstDay;
    private IReadOnlyList<CalendarView> _views = AllViews;
    private IReadOnlyList<CalendarEntry> _entries = [];
    private List<CalendarEntry> _visible = [];
    private readonly List<MonthWeek> _monthWeeks = [];
    private readonly List<DateOnly> _days = [];
    private IReadOnlyList<CalendarBar> _bars = [];
    private readonly List<IReadOnlyList<TimedBlock>> _blocks = [];
    private readonly List<(DateOnly Day, List<CalendarEntry> Items)> _agenda = [];
    private int _firstHour, _lastHour, _maxLanes;
    private CalendarEntry? _selected;
    private ElementReference _titleRef, _detailsRef;

    [Inject] private IServiceProvider Services { get; set; } = default!;

    /// <summary>Entries to show. Ids should be unique; they keep the selection when entries are replaced.</summary>
    [Parameter] public IReadOnlyList<CalendarEntry>? Entries { get; set; }

    [Parameter] public CalendarView View { get; set; } = CalendarView.Week;
    [Parameter] public EventCallback<CalendarView> ViewChanged { get; set; }

    /// <summary>A date inside the period shown. Defaults to today.</summary>
    [Parameter] public DateOnly? Date { get; set; }
    [Parameter] public EventCallback<DateOnly?> DateChanged { get; set; }

    /// <summary>Views offered in the toolbar, in order. Defaults to all four.</summary>
    [Parameter] public IReadOnlyList<CalendarView>? AvailableViews { get; set; }

    /// <summary>Defaults to the current culture's first day of the week.</summary>
    [Parameter] public DayOfWeek? FirstDayOfWeek { get; set; }

    /// <summary>First hour shown in week and day views (0–23). Widened automatically so no entry is hidden.</summary>
    [Parameter] public int FirstHour { get; set; } = 7;

    /// <summary>Hour at which week and day views end (1–24). Widened automatically so no entry is hidden.</summary>
    [Parameter] public int LastHour { get; set; } = 21;

    /// <summary>Pixel height of one hour in week and day views (28–120).</summary>
    [Parameter] public int HourHeight { get; set; } = 48;

    /// <summary>Granularity of picked time slots, in minutes (5–240).</summary>
    [Parameter] public int SlotMinutes { get; set; } = 30;

    /// <summary>Entries shown per day in month view before "+N more" (1–10).</summary>
    [Parameter] public int MaxEventsPerDay { get; set; } = 3;

    /// <summary>Days covered by agenda view (1–90).</summary>
    [Parameter] public int AgendaDays { get; set; } = 14;

    /// <summary>Time zone for "now", today and alarms. Defaults to the <see cref="TimeProvider"/>'s local zone (the server's in Blazor Server).</summary>
    [Parameter] public TimeZoneInfo? TimeZone { get; set; }

    /// <summary>Accessible name of the calendar region.</summary>
    [Parameter] public string Title { get; set; } = "Calendar";

    /// <summary>Shows a details panel for the selected entry.</summary>
    [Parameter] public bool ShowDetails { get; set; } = true;

    /// <summary>Actions rendered in the details panel, such as edit and delete.</summary>
    [Parameter] public RenderFragment<CalendarEntry>? DetailsActions { get; set; }

    /// <summary>Extra toolbar content, such as a "New event" button.</summary>
    [Parameter] public RenderFragment? ToolbarContent { get; set; }

    /// <summary>Shows fired alarms inside the calendar. <see cref="OnAlarm"/> is raised either way.</summary>
    [Parameter] public bool ShowAlarms { get; set; } = true;

    /// <summary>Minutes added by "Snooze". 0 hides the snooze button.</summary>
    [Parameter] public int SnoozeMinutes { get; set; } = 5;

    [Parameter] public EventCallback<CalendarAlarmNotification> OnAlarm { get; set; }
    [Parameter] public EventCallback<CalendarEntry> OnEntrySelected { get; set; }

    /// <summary>Raised when an empty time slot or day is clicked. Slots are only clickable when this has a delegate.</summary>
    [Parameter] public EventCallback<CalendarSlot> OnSlotSelected { get; set; }

    [Parameter] public bool Loading { get; set; }
    [Parameter] public string LoadingText { get; set; } = "Loading events…";
    [Parameter] public string EmptyText { get; set; } = "Nothing scheduled.";
    [Parameter] public string? Class { get; set; }

    private static CultureInfo Culture => CultureInfo.CurrentCulture;
    private bool Selectable => OnSlotSelected.HasDelegate;
    private int HourPx => Math.Clamp(HourHeight, 28, 120);
    private int Slot => Math.Clamp(SlotMinutes, 5, 240);
    private int Agenda => Math.Clamp(AgendaDays, 1, 90);

    private string StepName => _view switch
    {
        CalendarView.Month => "month",
        CalendarView.Week => "week",
        CalendarView.Day => "day",
        _ => "period"
    };

    private string RangeTitle
    {
        get
        {
            var (first, last) = CalendarMath.Range(_view, _date, _firstDay, Agenda);
            return _view switch
            {
                CalendarView.Month => _date.ToString("Y", Culture),
                CalendarView.Day => LongDate(_date),
                _ => $"{first.ToString("M", Culture)} – {last.ToString("M", Culture)}, {last.Year}"
            };
        }
    }

    protected override void OnInitialized()
    {
        _clock = Services.GetService<TimeProvider>() ?? TimeProvider.System;
    }

    protected override void OnParametersSet()
    {
        _now = Now();
        _today = DateOnly.FromDateTime(_now);
        _entries = Entries ?? [];
        _views = AvailableViews is { Count: > 0 } views ? views.Distinct().ToArray() : AllViews;

        if (_lastView != View)
        {
            _lastView = View;
            _view = View;
        }
        if (!_views.Contains(_view)) _view = _views[0];

        if (!_dateReceived || _lastDate != Date)
        {
            _dateReceived = true;
            _lastDate = Date;
            _date = Date ?? _today;
        }

        _firstDay = FirstDayOfWeek ?? Culture.DateTimeFormat.FirstDayOfWeek;
        _maxLanes = Math.Clamp(MaxEventsPerDay, 1, 10);

        if (_selected is not null) _selected = _entries.FirstOrDefault(e => e.Id == _selected.Id);
        Refresh(_snoozed);
        Refresh(_fired);

        BuildLayout();
        if (_started) Schedule();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _started = true;
            _lastCheck = Now();
            Schedule();
        }
        if (_focusDetails)
        {
            _focusDetails = false;
            await FocusAsync(_detailsRef);
        }
        else if (_focusTitle)
        {
            _focusTitle = false;
            await FocusAsync(_titleRef);
        }
    }

    private void Refresh(List<CalendarAlarmNotification> list)
    {
        for (var i = list.Count - 1; i >= 0; i--)
        {
            var current = _entries.FirstOrDefault(e => e.Id == list[i].Entry.Id);
            if (current is null) list.RemoveAt(i);
            else list[i] = list[i] with { Entry = current };
        }
    }

    private void BuildLayout()
    {
        var (first, last) = CalendarMath.Range(_view, _date, _firstDay, Agenda);
        _visible = _entries.Where(e => CalendarMath.Touches(CalendarMath.Span(e), first, last)).ToList();
        _monthWeeks.Clear();
        _days.Clear();
        _blocks.Clear();
        _agenda.Clear();
        _bars = [];

        switch (_view)
        {
            case CalendarView.Month:
                for (var start = first; start <= last; start = start.AddDays(7))
                {
                    var bars = CalendarMath.Bars(_visible, start, 7);
                    var counts = new int[7];
                    var hidden = new int[7];
                    foreach (var bar in bars)
                    {
                        for (var d = bar.Column; d < bar.Column + bar.Span; d++)
                        {
                            counts[d]++;
                            if (bar.Lane >= _maxLanes) hidden[d]++;
                        }
                    }
                    _monthWeeks.Add(new MonthWeek(start, bars, counts, hidden));
                }
                break;

            case CalendarView.Week:
            case CalendarView.Day:
                for (var day = first; day <= last; day = day.AddDays(1)) _days.Add(day);
                _bars = CalendarMath.Bars(_visible.Where(CalendarMath.IsBar), first, _days.Count);
                foreach (var day in _days) _blocks.Add(CalendarMath.DayBlocks(_visible, day, MinBlock));
                (_firstHour, _lastHour) = CalendarMath.HourRange(_blocks.SelectMany(b => b), FirstHour, LastHour, MinBlock);
                break;

            default:
                for (var day = first; day <= last; day = day.AddDays(1))
                {
                    var items = _visible
                        .Where(e => CalendarMath.Touches(CalendarMath.Span(e), day, day))
                        .OrderBy(e => e.AllDay ? 0 : 1)
                        .ThenBy(e => CalendarMath.Span(e).Start)
                        .ThenBy(e => e.Title, StringComparer.CurrentCulture)
                        .ToList();
                    if (items.Count > 0) _agenda.Add((day, items));
                }
                break;
        }
    }

    private async Task MoveAsync(int step) => await SetDateAsync(CalendarMath.Move(_view, _date, step, Agenda));

    private async Task GoTodayAsync() => await SetDateAsync(DateOnly.FromDateTime(Now()));

    private async Task SetDateAsync(DateOnly date)
    {
        _date = date;
        BuildLayout();
        await DateChanged.InvokeAsync(date);
    }

    private async Task SetViewAsync(CalendarView view)
    {
        if (view == _view) return;
        _view = view;
        BuildLayout();
        await ViewChanged.InvokeAsync(view);
    }

    private async Task OpenDayAsync(DateOnly date)
    {
        _date = date;
        if (_views.Contains(CalendarView.Day) && _view != CalendarView.Day)
        {
            _view = CalendarView.Day;
            BuildLayout();
            await ViewChanged.InvokeAsync(CalendarView.Day);
        }
        else
        {
            BuildLayout();
        }
        await DateChanged.InvokeAsync(date);
    }

    private async Task SelectAsync(CalendarEntry entry)
    {
        if (ShowDetails)
        {
            _selected = entry;
            _focusDetails = true;
        }
        await OnEntrySelected.InvokeAsync(entry);
    }

    private void CloseDetails()
    {
        _selected = null;
        _focusTitle = true;
    }

    private static readonly IReadOnlyDictionary<string, object> NoAttributes = new Dictionary<string, object>();

    private IReadOnlyDictionary<string, object> DaySlotAttributes(DateOnly date) => !Selectable ? NoAttributes : new Dictionary<string, object>
    {
        ["onclick"] = EventCallback.Factory.Create<MouseEventArgs>(this, () =>
            OnSlotSelected.InvokeAsync(new CalendarSlot(date.ToDateTime(TimeOnly.MinValue), date.ToDateTime(TimeOnly.MinValue), true)))
    };

    private IReadOnlyDictionary<string, object> TimeSlotAttributes(DateOnly date) => !Selectable ? NoAttributes : new Dictionary<string, object>
    {
        ["onclick"] = EventCallback.Factory.Create<MouseEventArgs>(this, args =>
        {
            var offset = double.IsFinite(args.OffsetY) ? Math.Max(0, args.OffsetY) : 0;
            var minutes = _firstHour * 60 + (int)(offset / HourPx * 60);
            minutes = Math.Min(minutes / Slot * Slot, _lastHour * 60 - Math.Min(Slot, 60));
            var start = date.ToDateTime(TimeOnly.MinValue).AddMinutes(Math.Max(0, minutes));
            return OnSlotSelected.InvokeAsync(new CalendarSlot(start, start.AddMinutes(Slot), false));
        })
    };

    private (double Top, double Length) BlockPosition(TimedBlock block)
    {
        var dayStart = block.Start.Date;
        var offset = _firstHour * 60;
        var top = (block.Start - dayStart).TotalMinutes - offset;
        var length = Math.Max((block.End - block.Start).TotalMinutes, MinBlock.TotalMinutes);
        var total = (_lastHour - _firstHour) * 60;
        return (top, Math.Max(1, Math.Min(length, total - top)));
    }

    private double? NowOffset()
    {
        var minutes = (_now - _now.Date).TotalMinutes - _firstHour * 60;
        return minutes >= 0 && minutes <= (_lastHour - _firstHour) * 60 ? minutes : null;
    }

    private string? DayClasses(DateOnly date) => date == _today ? "today" : null;

    private string? EntryClasses(CalendarEntry entry)
    {
        var span = CalendarMath.Span(entry);
        if (span.Length == TimeSpan.Zero) return span.Start < _now ? "past" : null;
        if (span.End <= _now) return "past";
        return span.Start <= _now ? "now" : null;
    }

    private static string Color(CalendarEntry entry) => ChartMath.SeriesColor(entry.Color is >= 1 and <= ChartMath.SeriesColors ? entry.Color - 1 : 0);

    private string DayLabel(DateOnly date, int? count)
    {
        var label = LongDate(date);
        if (date == _today) label += ", today";
        if (count is int c) label += c switch { 0 => ", no events", 1 => ", 1 event", _ => $", {c} events" };
        return label;
    }

    private string Describe(CalendarEntry entry)
    {
        var text = CalendarMath.When(entry, Culture);
        if (!string.IsNullOrWhiteSpace(entry.Location)) text += $", {entry.Location}";
        var alarms = Alarms(entry).Count;
        if (alarms > 0) text += alarms == 1 ? ", alarm set" : $", {alarms} alarms set";
        return text;
    }

    private RenderFragment? AlarmGlyph(CalendarEntry entry) => Alarms(entry).Count == 0 ? null : builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "fw-cal-bell");
        builder.AddAttribute(2, "aria-hidden", "true");
        builder.AddContent(3, "⏰");
        builder.CloseElement();
    };

    private IReadOnlyList<CalendarAlarm> Alarms(CalendarEntry entry)
    {
        var own = entry.Alarms ?? [];
        if (!_snoozed.Any(s => s.Entry.Id == entry.Id)) return own;
        return [.. own, .. _snoozed.Where(s => s.Entry.Id == entry.Id).Select(s => s.Alarm)];
    }

    private string AlarmTime(CalendarAlarm alarm, EntrySpan span)
    {
        var lead = span.Start - alarm.At;
        var relative = lead == TimeSpan.Zero ? "at start"
            : lead > TimeSpan.Zero ? $"{CalendarMath.Duration(lead)} before"
            : $"{CalendarMath.Duration(-lead)} after start";
        return $"{alarm.At.ToString("g", Culture)} ({relative})";
    }

    private string AlarmMessage(CalendarAlarmNotification notification)
    {
        if (!string.IsNullOrWhiteSpace(notification.Alarm.Label)) return notification.Alarm.Label;
        var entry = notification.Entry;
        var span = CalendarMath.Span(entry);
        if (entry.AllDay) return $"{LongDate(span.FirstDay)} · all day";
        var until = span.Start - _now;
        if (until >= TimeSpan.FromMinutes(1)) return $"Starts in {CalendarMath.Duration(until)} · {Time(span.Start)}";
        if (until > TimeSpan.FromMinutes(-1)) return "Starting now";
        return span.End > _now ? $"Started at {Time(span.Start)}" : $"Ended at {Time(span.End)}";
    }

    private string AgendaTime(CalendarEntry entry, DateOnly day)
    {
        var span = CalendarMath.Span(entry);
        string text;
        if (entry.AllDay) text = "All day";
        else if (span.Length == TimeSpan.Zero) text = Time(span.Start);
        else if (span.Days == 1) text = TimeRange(span);
        else if (day == span.FirstDay) text = $"From {Time(span.Start)}";
        else if (day == span.LastDay) text = $"Until {Time(span.End)}";
        else text = "All day";
        return span.Days > 1 ? $"{text} · day {day.DayNumber - span.FirstDay.DayNumber + 1} of {span.Days}" : text;
    }

    private static string TimeRange(EntrySpan span) =>
        span.Length == TimeSpan.Zero ? Time(span.Start) : $"{Time(span.Start)} – {Time(span.End)}";

    private static string Time(DateTime value) => CalendarMath.Time(value, Culture);
    private static string LongDate(DateOnly value) => CalendarMath.LongDate(value, Culture);

    private DateTime Now() => TimeZone is null
        ? _clock.GetLocalNow().DateTime
        : TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), TimeZone).DateTime;

    private IEnumerable<CalendarAlarmNotification> PendingAlarms() =>
        _entries.SelectMany(e => (e.Alarms ?? []).Select(a => new CalendarAlarmNotification(e, a))).Concat(_snoozed);

    private static string Key(CalendarAlarmNotification n) => $"{n.Entry.Id}|{n.Alarm.At.Ticks}|{n.Alarm.Label}";

    private void Schedule()
    {
        _timer?.Dispose();
        _timer = null;
        if (!_started || _disposed) return;

        var now = Now();
        var due = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute)).AddMinutes(1);
        foreach (var pending in PendingAlarms())
        {
            if (pending.Alarm.At > _lastCheck && pending.Alarm.At < due && !_done.Contains(Key(pending))) due = pending.Alarm.At;
        }
        var delay = due - now;
        _timer = _clock.CreateTimer(static state => _ = ((WorkspaceCalendar)state!).TickSafeAsync(), this, delay > TimeSpan.Zero ? delay : TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }

    private async Task TickSafeAsync()
    {
        try
        {
            await InvokeAsync(TickAsync);
        }
        catch (Exception ex) when (!_disposed)
        {
            await DispatchExceptionAsync(ex);
        }
        catch (Exception) when (_disposed)
        {
        }
    }

    private async Task TickAsync()
    {
        if (_disposed) return;
        var now = Now();
        var due = PendingAlarms()
            .Where(p => p.Alarm.At > _lastCheck && p.Alarm.At <= now && _done.Add(Key(p)))
            .OrderBy(p => p.Alarm.At)
            .ToList();
        _lastCheck = now;
        _now = now;
        _today = DateOnly.FromDateTime(now);
        _snoozed.RemoveAll(s => due.Contains(s));
        BuildLayout();

        if (ShowAlarms)
        {
            foreach (var notification in due)
            {
                _fired.Insert(0, notification);
            }
            if (_fired.Count > MaxFired) _fired.RemoveRange(MaxFired, _fired.Count - MaxFired);
        }
        StateHasChanged();

        foreach (var notification in due)
        {
            await OnAlarm.InvokeAsync(notification);
        }
        Schedule();
    }

    private void Snooze(CalendarAlarmNotification notification)
    {
        _fired.Remove(notification);
        var minutes = Math.Clamp(SnoozeMinutes, 1, 24 * 60);
        _snoozed.Add(notification with { Alarm = new CalendarAlarm(Now().AddMinutes(minutes), notification.Alarm.Label) });
        Schedule();
    }

    private void Dismiss(CalendarAlarmNotification notification) => _fired.Remove(notification);

    private static async Task FocusAsync(ElementReference element)
    {
        try
        {
            await element.FocusAsync();
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _timer?.Dispose();
        _timer = null;
        GC.SuppressFinalize(this);
    }

    private sealed record MonthWeek(DateOnly Start, IReadOnlyList<CalendarBar> Bars, int[] Counts, int[] Hidden);
}
