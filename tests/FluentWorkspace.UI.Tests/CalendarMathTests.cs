using System.Globalization;

namespace FluentWorkspace.UI.Tests;

public class CalendarMathTests
{
    // 2026-12-03 is a Thursday; December 2026 starts on a Tuesday and ends on a Thursday.
    private static readonly DateOnly Thursday = new(2026, 12, 3);
    private static readonly DateTime Day = new(2026, 12, 3);
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");
    private static readonly TimeSpan MinBlock = TimeSpan.FromMinutes(20);

    private static CalendarEntry Timed(string id, double startHour, double endHour, int day = 0) =>
        new(id, id, Day.AddDays(day).AddHours(startHour), Day.AddDays(day).AddHours(endHour));

    [Fact]
    public void All_day_entries_cover_whole_days_inclusive()
    {
        var span = CalendarMath.Span(CalendarEntry.ForDays("a", "A", Thursday, Thursday.AddDays(2)));

        Assert.Equal(Day, span.Start);
        Assert.Equal(Day.AddDays(3), span.End);
        Assert.Equal(Thursday.AddDays(2), span.LastDay);
        Assert.Equal(3, span.Days);
    }

    [Fact]
    public void All_day_entries_ending_before_they_start_cover_one_day()
    {
        var span = CalendarMath.Span(new CalendarEntry("a", "A", Day.AddHours(9), Day.AddDays(-2)) { AllDay = true });

        Assert.Equal((Day, Day.AddDays(1)), (span.Start, span.End));
    }

    [Fact]
    public void Timed_entries_ending_before_they_start_have_zero_length()
    {
        var span = CalendarMath.Span(new CalendarEntry("a", "A", Day.AddHours(10), Day.AddHours(9)));

        Assert.Equal(TimeSpan.Zero, span.Length);
        Assert.Equal(Thursday, span.LastDay);
    }

    [Fact]
    public void Timed_entries_ending_at_midnight_end_on_the_previous_day() =>
        Assert.Equal(Thursday, CalendarMath.Span(Timed("a", 22, 24)).LastDay);

    [Theory]
    [InlineData(23, false)]
    [InlineData(24, true)]
    [InlineData(48, true)]
    public void Timed_entries_of_a_day_or_more_are_bars(double hours, bool expected) =>
        Assert.Equal(expected, CalendarMath.IsBar(Timed("a", 8, 8 + hours)));

    [Fact]
    public void All_day_entries_are_bars() =>
        Assert.True(CalendarMath.IsBar(CalendarEntry.ForDays("a", "A", Thursday, Thursday)));

    [Theory]
    [InlineData(DayOfWeek.Monday, 30)]
    [InlineData(DayOfWeek.Sunday, 29)]
    [InlineData(DayOfWeek.Thursday, 3)]
    public void WeekStart_finds_the_first_day_of_the_week(DayOfWeek firstDay, int expectedDay)
    {
        var start = CalendarMath.WeekStart(Thursday, firstDay);

        Assert.Equal(expectedDay, start.Day);
        Assert.Equal(firstDay, start.DayOfWeek);
    }

    [Fact]
    public void Month_range_covers_whole_weeks_around_the_month() =>
        Assert.Equal((new DateOnly(2026, 11, 30), new DateOnly(2027, 1, 3)), CalendarMath.Range(CalendarView.Month, Thursday, DayOfWeek.Monday, 14));

    [Theory]
    [InlineData(CalendarView.Week, 2026, 11, 30, 2026, 12, 6)]
    [InlineData(CalendarView.Day, 2026, 12, 3, 2026, 12, 3)]
    [InlineData(CalendarView.Agenda, 2026, 12, 3, 2026, 12, 16)]
    public void Range_covers_the_view(CalendarView view, int y1, int m1, int d1, int y2, int m2, int d2) =>
        Assert.Equal((new DateOnly(y1, m1, d1), new DateOnly(y2, m2, d2)), CalendarMath.Range(view, Thursday, DayOfWeek.Monday, 14));

    [Theory]
    [InlineData(CalendarView.Month, 1, 2027, 1, 3)]
    [InlineData(CalendarView.Week, -1, 2026, 11, 26)]
    [InlineData(CalendarView.Day, 1, 2026, 12, 4)]
    [InlineData(CalendarView.Agenda, 1, 2026, 12, 17)]
    public void Move_steps_by_the_view_period(CalendarView view, int step, int year, int month, int day) =>
        Assert.Equal(new DateOnly(year, month, day), CalendarMath.Move(view, Thursday, step, 14));

    [Fact]
    public void Move_by_month_clamps_to_the_last_day() =>
        Assert.Equal(new DateOnly(2027, 2, 28), CalendarMath.Move(CalendarView.Month, new DateOnly(2027, 1, 31), 1, 14));

    [Fact]
    public void DayBlocks_put_overlapping_entries_side_by_side()
    {
        var blocks = CalendarMath.DayBlocks([Timed("c", 15, 16), Timed("b", 13.5, 14.5), Timed("a", 13, 14)], Thursday, MinBlock);

        Assert.Equal(["a", "b", "c"], blocks.Select(b => b.Entry.Id));
        Assert.Equal([(0, 2), (1, 2), (0, 1)], blocks.Select(b => (b.Column, b.Columns)));
    }

    [Fact]
    public void DayBlocks_reuse_free_columns_within_a_cluster()
    {
        var blocks = CalendarMath.DayBlocks([Timed("long", 9, 12), Timed("first", 9, 10), Timed("second", 10, 11)], Thursday, MinBlock);

        Assert.Equal([("long", 0), ("first", 1), ("second", 1)], blocks.Select(b => (b.Entry.Id, b.Column)));
        Assert.All(blocks, b => Assert.Equal(2, b.Columns));
    }

    [Fact]
    public void DayBlocks_treat_short_entries_as_the_minimum_length_when_packing()
    {
        var blocks = CalendarMath.DayBlocks([Timed("a", 10, 10 + 5 / 60d), Timed("b", 10 + 10 / 60d, 10.5)], Thursday, MinBlock);

        Assert.Equal([(0, 2), (1, 2)], blocks.Select(b => (b.Column, b.Columns)));
    }

    [Fact]
    public void DayBlocks_split_overnight_entries_across_days()
    {
        var overnight = Timed("night", 22, 26);

        var first = Assert.Single(CalendarMath.DayBlocks([overnight], Thursday, MinBlock));
        var second = Assert.Single(CalendarMath.DayBlocks([overnight], Thursday.AddDays(1), MinBlock));

        Assert.Equal((Day.AddHours(22), Day.AddDays(1), false, true), (first.Start, first.End, first.ContinuesBefore, first.ContinuesAfter));
        Assert.Equal((Day.AddDays(1), Day.AddDays(1).AddHours(2), true, false), (second.Start, second.End, second.ContinuesBefore, second.ContinuesAfter));
    }

    [Fact]
    public void DayBlocks_include_zero_length_entries_on_their_day_only()
    {
        var reminder = Timed("r", 24, 24);

        Assert.Empty(CalendarMath.DayBlocks([reminder], Thursday, MinBlock));
        Assert.Single(CalendarMath.DayBlocks([reminder], Thursday.AddDays(1), MinBlock));
    }

    [Fact]
    public void DayBlocks_skip_bars() =>
        Assert.Empty(CalendarMath.DayBlocks([CalendarEntry.ForDays("a", "A", Thursday, Thursday), Timed("b", 8, 32)], Thursday, MinBlock));

    [Fact]
    public void Bars_pack_entries_into_the_lowest_free_lane_and_mark_continuation()
    {
        var monday = new DateOnly(2026, 11, 30);
        var bars = CalendarMath.Bars(
        [
            CalendarEntry.ForDays("sprint", "Sprint", new(2026, 11, 23), new(2026, 12, 10)),
            CalendarEntry.ForDays("conf", "Conference", new(2026, 12, 2), new(2026, 12, 4)),
            CalendarEntry.ForDays("weekend", "Weekend", new(2026, 12, 5), new(2026, 12, 6)),
            CalendarEntry.ForDays("later", "Later", new(2026, 12, 8), new(2026, 12, 8))
        ], monday, 7);

        Assert.Equal(
            [("sprint", 0, 7, 0, true, true), ("conf", 2, 3, 1, false, false), ("weekend", 5, 2, 1, false, false)],
            bars.Select(b => (b.Entry.Id, b.Column, b.Span, b.Lane, b.ContinuesBefore, b.ContinuesAfter)));
    }

    [Fact]
    public void Bars_place_timed_multi_day_entries_on_the_days_they_touch()
    {
        var bar = Assert.Single(CalendarMath.Bars([Timed("night", 22, 26)], new DateOnly(2026, 11, 30), 7));

        Assert.Equal((3, 2), (bar.Column, bar.Span));
    }

    [Fact]
    public void HourRange_keeps_the_defaults_when_everything_fits() =>
        Assert.Equal((7, 21), CalendarMath.HourRange(CalendarMath.DayBlocks([Timed("a", 9, 10)], Thursday, MinBlock), 7, 21, MinBlock));

    [Fact]
    public void HourRange_widens_to_show_early_and_late_entries() =>
        Assert.Equal((6, 24), CalendarMath.HourRange(CalendarMath.DayBlocks([Timed("a", 6.5, 7.5), Timed("b", 22, 26)], Thursday, MinBlock), 7, 21, MinBlock));

    [Fact]
    public void HourRange_widens_for_the_minimum_length_of_late_reminders() =>
        Assert.Equal((7, 22), CalendarMath.HourRange(CalendarMath.DayBlocks([Timed("a", 20.9, 20.9)], Thursday, MinBlock), 7, 21, MinBlock));

    [Theory]
    [InlineData(0, "")]
    [InlineData(0.2, "<1 min")]
    [InlineData(15, "15 min")]
    [InlineData(60, "1 h")]
    [InlineData(90, "1 h 30 min")]
    [InlineData(24 * 60, "1 day")]
    [InlineData(28 * 60, "1 day 4 h")]
    [InlineData(3 * 24 * 60, "3 days")]
    [InlineData(14 * 24 * 60, "2 weeks")]
    public void Duration_is_short_and_readable(double minutes, string expected) =>
        Assert.Equal(expected, CalendarMath.Duration(TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData(1, "1 day")]
    [InlineData(5, "5 days")]
    [InlineData(7, "1 week")]
    [InlineData(21, "3 weeks")]
    public void Days_uses_weeks_for_whole_weeks(int days, string expected) =>
        Assert.Equal(expected, CalendarMath.Days(days));

    [Fact]
    public void When_describes_all_day_entries() =>
        Assert.Equal("Thursday, December 3, 2026, all day", CalendarMath.When(CalendarEntry.ForDays("a", "A", Thursday, Thursday), EnUs));

    [Fact]
    public void When_describes_multi_day_all_day_entries() =>
        Assert.Equal("Thursday, December 3, 2026 to Saturday, December 5, 2026, all day, 3 days",
            CalendarMath.When(CalendarEntry.ForDays("a", "A", Thursday, Thursday.AddDays(2)), EnUs));

    [Fact]
    public void When_describes_timed_entries_with_their_duration() =>
        Assert.Equal($"Thursday, December 3, 2026, {T(13)} to {T(14.5)}, 1 h 30 min", CalendarMath.When(Timed("a", 13, 14.5), EnUs));

    [Fact]
    public void When_describes_overnight_entries_with_both_dates() =>
        Assert.Equal($"Thursday, December 3, 2026 {T(22)} to Friday, December 4, 2026 {T(26)}, 4 h", CalendarMath.When(Timed("a", 22, 26), EnUs));

    [Fact]
    public void When_describes_zero_length_entries_as_a_point_in_time() =>
        Assert.Equal($"Thursday, December 3, 2026, {T(16)}", CalendarMath.When(Timed("a", 16, 16), EnUs));

    [Theory]
    [InlineData("en-US", 9, "9 AM")]
    [InlineData("en-US", 13, "1 PM")]
    [InlineData("en-GB", 9, "09:00")]
    [InlineData("de-DE", 13, "13:00")]
    public void HourLabel_follows_the_culture_clock(string culture, int hour, string expected) =>
        Assert.Equal(expected, CalendarMath.HourLabel(hour, CultureInfo.GetCultureInfo(culture)));

    private static string T(double hours) => Day.AddHours(hours).ToString("t", EnUs);
}
