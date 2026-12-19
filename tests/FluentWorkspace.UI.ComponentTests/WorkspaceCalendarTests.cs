using System.Globalization;
using FluentWorkspace.UI.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace FluentWorkspace.UI.ComponentTests;

public class WorkspaceCalendarTests : WorkspaceTestContext
{
    // Thursday 3 December 2026, 10:00 (the test clock's local zone is UTC).
    private static readonly DateTime Day = new(2026, 12, 3);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Day);
    private readonly ManualTimeProvider _clock = new(new DateTimeOffset(Day.AddHours(10), TimeSpan.Zero));
    private readonly (CultureInfo Culture, CultureInfo UICulture) _culture;

    public WorkspaceCalendarTests()
    {
        _culture = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        Services.AddSingleton<TimeProvider>(_clock);
    }

    protected override ValueTask DisposeAsyncCore()
    {
        (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = _culture;
        return base.DisposeAsyncCore();
    }

    private static CalendarEntry Timed(string title, double startHour, double endHour, int day = 0) =>
        new(title, title, Day.AddDays(day).AddHours(startHour), Day.AddDays(day).AddHours(endHour));

    private static string T(double hours) => Day.AddHours(hours).ToString("t", CultureInfo.GetCultureInfo("en-US"));

    private IRenderedComponent<WorkspaceCalendar> RenderCalendar(IReadOnlyList<CalendarEntry> entries, Action<ComponentParameterCollectionBuilder<WorkspaceCalendar>>? configure = null) =>
        Render<WorkspaceCalendar>(p =>
        {
            p.Add(x => x.Entries, entries).Add(x => x.FirstDayOfWeek, DayOfWeek.Monday);
            configure?.Invoke(p);
        });

    // Week and day views

    [Fact]
    public void Week_view_starts_on_the_first_day_of_the_week_and_marks_today()
    {
        var cut = RenderCalendar([]);

        var heads = cut.FindAll(".fw-cal-colhead");
        Assert.Equal(7, heads.Count);
        Assert.Equal("Monday, November 30, 2026", heads[0].GetAttribute("aria-label"));
        Assert.Equal("Thursday, December 3, 2026, today", heads[3].GetAttribute("aria-label"));
        Assert.Contains("today", heads[3].ClassList);
        Assert.Equal("November 30 – December 6, 2026", cut.Find(".fw-cal-title").TextContent);
        Assert.Equal("Calendar", cut.Find("section.fw-cal").GetAttribute("aria-label"));
    }

    [Fact]
    public void Overlapping_entries_share_the_day_column()
    {
        var cut = RenderCalendar([Timed("Review", 13, 14), Timed("Sync", 13.5, 14.5)]);

        var blocks = cut.FindAll(".fw-cal-block");
        Assert.Equal(2, blocks.Count);
        Assert.StartsWith("--fw-top:360;--fw-len:60;--fw-col:0;--fw-cols:2;", blocks[0].GetAttribute("style"));
        Assert.StartsWith("--fw-top:390;--fw-len:60;--fw-col:1;--fw-cols:2;", blocks[1].GetAttribute("style"));
        Assert.Contains($"Thursday, December 3, 2026, {T(13)} to {T(14)}, 1 h", blocks[0].TextContent);
    }

    [Fact]
    public void Overnight_entries_are_split_across_days_and_widen_the_hours()
    {
        var cut = RenderCalendar([Timed("Cut-over", 22, 26)]);

        var blocks = cut.FindAll(".fw-cal-block");
        Assert.Equal(2, blocks.Count);
        Assert.Contains("cont-after", blocks[0].ClassList);
        Assert.Contains("cont-before", blocks[1].ClassList);
        Assert.Contains("--fw-cal-hours:24;", cut.Find(".fw-cal-timegrid").GetAttribute("style"));
        Assert.All(blocks, b => Assert.Contains($"{T(22)} – {T(26)}", b.TextContent));
    }

    [Fact]
    public void All_day_and_multi_day_entries_are_bars_in_the_all_day_lane()
    {
        var cut = RenderCalendar([CalendarEntry.ForDays("sprint", "Sprint", Today.AddDays(-2), Today.AddDays(7)), Timed("On call", 8, 8 + 48)]);

        Assert.Empty(cut.FindAll(".fw-cal-block"));
        var bars = cut.FindAll(".fw-cal-allday .fw-cal-chip");
        Assert.Equal(2, bars.Count);
        Assert.StartsWith("grid-column:2 / span 6;grid-row:1;", bars[0].GetAttribute("style"));
        Assert.Contains("cont-after", bars[0].ClassList);
        Assert.StartsWith("grid-column:4 / span 3;grid-row:2;", bars[1].GetAttribute("style"));
    }

    [Fact]
    public void Day_view_shows_a_now_line_that_follows_the_clock()
    {
        var cut = RenderCalendar([], p => p.Add(x => x.View, CalendarView.Day));

        Assert.Equal("--fw-top:180", cut.Find(".fw-cal-now").GetAttribute("style"));
        Assert.Single(cut.FindAll(".fw-cal-colhead"));

        _clock.Advance(TimeSpan.FromMinutes(30));

        cut.WaitForAssertion(() => Assert.Equal("--fw-top:210", cut.Find(".fw-cal-now").GetAttribute("style")));
    }

    // Month view

    [Fact]
    public void Month_view_shows_whole_weeks_and_collapses_extra_entries()
    {
        CalendarView? view = null;
        DateOnly? date = null;
        var cut = RenderCalendar([Timed("One", 9, 10), Timed("Two", 10, 11), Timed("Three", 11, 12)], p => p
            .Add(x => x.View, CalendarView.Month)
            .Add(x => x.Date, Today)
            .Add(x => x.MaxEventsPerDay, 2)
            .Add(x => x.ViewChanged, v => view = v)
            .Add(x => x.DateChanged, d => date = d));

        var dates = cut.FindAll(".fw-cal-date");
        Assert.Equal(35, dates.Count);
        Assert.Equal("30", dates[0].TextContent);
        Assert.Contains("outside", dates[0].ClassList);
        Assert.Equal("Thursday, December 3, 2026, today, 3 events", dates[3].GetAttribute("aria-label"));
        Assert.Equal("December 2026", cut.Find(".fw-cal-title").TextContent);
        Assert.Equal(2, cut.FindAll(".fw-cal-chip").Count);

        var more = cut.Find(".fw-cal-more");
        Assert.Equal("+1 more", more.TextContent);
        Assert.Equal("1 more on Thursday, December 3, 2026", more.GetAttribute("aria-label"));

        more.Click();

        Assert.Equal(CalendarView.Day, view);
        Assert.Equal(Today, date);
        Assert.Equal("Thursday, December 3, 2026", cut.Find(".fw-cal-title").TextContent);
        Assert.Equal(3, cut.FindAll(".fw-cal-block").Count);
    }

    // Toolbar

    [Fact]
    public void Previous_next_and_today_move_the_period()
    {
        var dates = new List<DateOnly?>();
        var cut = RenderCalendar([], p => p.Add(x => x.DateChanged, d => dates.Add(d)));

        Button(cut, "Next week").Click();
        Assert.Equal("December 7 – December 13, 2026", cut.Find(".fw-cal-title").TextContent);

        Button(cut, "Previous week").Click();
        Button(cut, "Previous week").Click();
        Assert.Equal("November 23 – November 29, 2026", cut.Find(".fw-cal-title").TextContent);

        Button(cut, "Today").Click();
        Assert.Equal("November 30 – December 6, 2026", cut.Find(".fw-cal-title").TextContent);
        Assert.Equal([Today.AddDays(7), Today, Today.AddDays(-7), Today], dates);
    }

    [Fact]
    public void View_buttons_report_the_current_view_and_switch_it()
    {
        CalendarView? changed = null;
        var cut = RenderCalendar([], p => p.Add(x => x.ViewChanged, v => changed = v));

        Assert.Equal("true", Button(cut, "Week").GetAttribute("aria-pressed"));
        Assert.Equal("false", Button(cut, "Month").GetAttribute("aria-pressed"));

        Button(cut, "Month").Click();

        Assert.Equal(CalendarView.Month, changed);
        Assert.Equal("true", Button(cut, "Month").GetAttribute("aria-pressed"));
        Assert.NotNull(cut.Find(".fw-cal-month"));
    }

    [Fact]
    public void Available_views_limit_the_toolbar_and_fall_back_to_the_first()
    {
        var cut = RenderCalendar([], p => p.Add(x => x.View, CalendarView.Month).Add(x => x.AvailableViews, [CalendarView.Agenda]));

        Assert.Empty(cut.FindAll(".fw-cal-views"));
        Assert.NotNull(cut.Find(".fw-chart-empty"));
    }

    [Fact]
    public void A_new_view_parameter_replaces_internal_navigation()
    {
        var cut = RenderCalendar([]);
        Button(cut, "Month").Click();

        cut.Render(p => p.Add(x => x.View, CalendarView.Day));

        Assert.Equal("Thursday, December 3, 2026", cut.Find(".fw-cal-title").TextContent);
    }

    // Agenda

    [Fact]
    public void Agenda_lists_each_day_of_multi_day_entries()
    {
        var cut = RenderCalendar([Timed("Cut-over", 22, 26), CalendarEntry.ForDays("trip", "Trip", Today, Today.AddDays(2))], p => p
            .Add(x => x.View, CalendarView.Agenda)
            .Add(x => x.AgendaDays, 3));

        Assert.Equal(3, cut.FindAll(".fw-cal-agenda section").Count);
        Assert.Equal(
            ["All day · day 1 of 3", $"From {T(22)} · day 1 of 2", "All day · day 2 of 3", $"Until {T(26)} · day 2 of 2", "All day · day 3 of 3"],
            cut.FindAll(".fw-cal-agenda-time").Select(e => e.TextContent));
        Assert.Contains("Today", cut.Find(".fw-cal-agenda h3").TextContent);
    }

    [Fact]
    public void Agenda_shows_the_empty_text_and_loading_state()
    {
        var cut = RenderCalendar([], p => p.Add(x => x.View, CalendarView.Agenda).Add(x => x.EmptyText, "All clear."));

        Assert.Equal("All clear.", cut.Find(".fw-chart-empty").TextContent);

        cut.Render(p => p.Add(x => x.Loading, true));

        Assert.Equal("true", cut.Find("section.fw-cal").GetAttribute("aria-busy"));
        Assert.Equal("Loading events…", cut.Find(".fw-cal-status").TextContent);
    }

    // Details

    [Fact]
    public void Selecting_an_entry_shows_its_details_and_actions()
    {
        CalendarEntry? selected = null;
        var entry = Timed("Review", 13, 14) with
        {
            Location = "Room 4",
            Description = "Bring notes.",
            Alarms = [CalendarAlarm.Before(Day.AddHours(13), TimeSpan.FromMinutes(15))]
        };
        var cut = RenderCalendar([entry], p => p
            .Add(x => x.OnEntrySelected, e => selected = e)
            .Add(x => x.DetailsActions, e => $"Edit {e.Title}"));

        cut.Find(".fw-cal-block").Click();

        Assert.Same(entry, selected);
        var details = cut.Find(".fw-cal-details");
        Assert.Equal("Review", details.QuerySelector("h3")!.TextContent);
        Assert.Equal(["When", "Where", "Alarms"], details.QuerySelectorAll("dt").Select(d => d.TextContent));
        Assert.Contains($"{Day.AddHours(12.75).ToString("g", CultureInfo.CurrentCulture)} (15 min before)", details.TextContent);
        Assert.Equal("Bring notes.", details.QuerySelector(".fw-cal-details-text")!.TextContent);
        Assert.Equal("Edit Review", details.QuerySelector(".fw-cal-details-actions")!.TextContent);
        Assert.Contains("has-details", cut.Find(".fw-cal-layout").ClassList);

        Button(cut, "Close details").Click();

        Assert.Empty(cut.FindAll(".fw-cal-details"));
    }

    [Fact]
    public void Details_follow_entry_updates_by_id_and_close_when_removed()
    {
        var cut = RenderCalendar([Timed("Review", 13, 14)]);
        cut.Find(".fw-cal-block").Click();

        cut.Render(p => p.Add(x => x.Entries, [new CalendarEntry("Review", "Design review", Day.AddHours(13), Day.AddHours(14))]));
        Assert.Equal("Design review", cut.Find(".fw-cal-details h3").TextContent);

        cut.Render(p => p.Add(x => x.Entries, []));
        Assert.Empty(cut.FindAll(".fw-cal-details"));
    }

    [Fact]
    public void Details_can_be_turned_off()
    {
        CalendarEntry? selected = null;
        var cut = RenderCalendar([Timed("Review", 13, 14)], p => p.Add(x => x.ShowDetails, false).Add(x => x.OnEntrySelected, e => selected = e));

        cut.Find(".fw-cal-block").Click();

        Assert.NotNull(selected);
        Assert.Empty(cut.FindAll(".fw-cal-details"));
    }

    // Slots

    [Fact]
    public void Clicking_empty_time_picks_a_slot_snapped_to_the_slot_length()
    {
        CalendarSlot? slot = null;
        var cut = RenderCalendar([], p => p.Add(x => x.OnSlotSelected, s => slot = s));

        cut.FindAll(".fw-cal-col")[3].Click(new MouseEventArgs { OffsetY = 100 });
        Assert.Equal(new CalendarSlot(Day.AddHours(9), Day.AddHours(9.5), false), slot);

        cut.FindAll(".fw-cal-allday .fw-cal-cell")[0].Click();
        Assert.Equal(new CalendarSlot(Day.AddDays(-3), Day.AddDays(-3), true), slot);
    }

    [Fact]
    public void Slots_are_only_clickable_with_a_handler()
    {
        var plain = RenderCalendar([]);
        var selectable = RenderCalendar([], p => p.Add(x => x.OnSlotSelected, _ => { }));

        Assert.All(plain.FindAll(".fw-cal-col, .fw-cal-cell"), e => Assert.False(e.HasAttribute("blazor:onclick")));
        Assert.All(plain.FindAll(".fw-cal-col"), e => Assert.DoesNotContain("selectable", e.ClassList));
        Assert.All(selectable.FindAll(".fw-cal-col, .fw-cal-cell"), e => Assert.True(e.HasAttribute("blazor:onclick")));
    }

    // Alarms

    [Fact]
    public void Alarms_fire_once_at_their_time()
    {
        var fired = new List<CalendarAlarmNotification>();
        var entry = Timed("Review", 10.5, 11) with { Alarms = [CalendarAlarm.Before(Day.AddHours(10.5), TimeSpan.FromMinutes(15))] };
        var cut = RenderCalendar([entry], p => p.Add(x => x.OnAlarm, n => fired.Add(n)));

        _clock.Advance(TimeSpan.FromMinutes(14));
        Assert.Empty(cut.FindAll(".fw-cal-alarm"));
        Assert.Empty(fired);

        _clock.Advance(TimeSpan.FromMinutes(1));

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".fw-cal-alarm")));
        Assert.Contains($"Starts in 15 min · {T(10.5)}", cut.Find(".fw-cal-alarm").TextContent);
        var notification = Assert.Single(fired);
        Assert.Same(entry, notification.Entry);

        _clock.Advance(TimeSpan.FromMinutes(30));
        Assert.Single(fired);
    }

    [Fact]
    public void Alarm_labels_replace_the_default_message()
    {
        var entry = Timed("Deploy", 10, 10) with { Alarms = [new CalendarAlarm(Day.AddHours(10).AddSeconds(30), "Run the smoke tests")] };
        var cut = RenderCalendar([entry]);

        _clock.Advance(TimeSpan.FromSeconds(30));

        cut.WaitForAssertion(() => Assert.Contains("Run the smoke tests", cut.Find(".fw-cal-alarm").TextContent));
    }

    [Fact]
    public void Alarms_due_before_the_calendar_rendered_do_not_fire()
    {
        var fired = 0;
        var entry = Timed("Stand-up", 9.5, 9.75) with { Alarms = [new CalendarAlarm(Day.AddHours(9.5))] };
        var cut = RenderCalendar([entry], p => p.Add(x => x.OnAlarm, _ => fired++));

        _clock.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(0, fired);
        Assert.Empty(cut.FindAll(".fw-cal-alarm"));
    }

    [Fact]
    public void Snoozed_alarms_fire_again_and_dismissed_alarms_go_away()
    {
        var fired = 0;
        var entry = Timed("Review", 10.5, 11) with { Alarms = [new CalendarAlarm(Day.AddHours(10).AddMinutes(1))] };
        var cut = RenderCalendar([entry], p => p.Add(x => x.OnAlarm, _ => fired++).Add(x => x.SnoozeMinutes, 5));

        _clock.Advance(TimeSpan.FromMinutes(1));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".fw-cal-alarm")));

        Button(cut, "Snooze Review for 5 minutes").Click();
        Assert.Empty(cut.FindAll(".fw-cal-alarm"));

        _clock.Advance(TimeSpan.FromMinutes(5));
        cut.WaitForAssertion(() => Assert.Equal(2, fired));
        Assert.Single(cut.FindAll(".fw-cal-alarm"));

        Button(cut, "Dismiss alarm for Review").Click();
        Assert.Empty(cut.FindAll(".fw-cal-alarm"));
    }

    [Fact]
    public void Hidden_alarms_still_raise_the_callback()
    {
        var fired = 0;
        var entry = Timed("Review", 10.5, 11) with { Alarms = [new CalendarAlarm(Day.AddHours(10).AddMinutes(1))] };
        var cut = RenderCalendar([entry], p => p.Add(x => x.ShowAlarms, false).Add(x => x.OnAlarm, _ => fired++));

        _clock.Advance(TimeSpan.FromMinutes(1));

        cut.WaitForAssertion(() => Assert.Equal(1, fired));
        Assert.Empty(cut.FindAll(".fw-cal-alarm"));
    }

    [Fact]
    public void Disposing_stops_the_clock()
    {
        var cut = RenderCalendar([]);
        Assert.Equal(1, _clock.ActiveTimers);

        cut.Instance.Dispose();

        Assert.Equal(0, _clock.ActiveTimers);
    }

    [Fact]
    public void Time_zone_parameter_sets_today_and_now()
    {
        var cut = RenderCalendar([], p => p
            .Add(x => x.View, CalendarView.Day)
            .Add(x => x.TimeZone, TimeZoneInfo.CreateCustomTimeZone("Plus14", TimeSpan.FromHours(14), "Plus14", "Plus14")));

        // 10:00 UTC is midnight on Friday at UTC+14, before the first visible hour.
        Assert.Equal("Friday, December 4, 2026", cut.Find(".fw-cal-title").TextContent);
        Assert.Empty(cut.FindAll(".fw-cal-now"));

        cut.Render(p => p.Add(x => x.TimeZone, TimeZoneInfo.CreateCustomTimeZone("Plus2", TimeSpan.FromHours(2), "Plus2", "Plus2")).Add(x => x.Date, Today));

        Assert.Equal("--fw-top:300", cut.Find(".fw-cal-now").GetAttribute("style"));
    }
}
