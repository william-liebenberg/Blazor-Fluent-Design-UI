using System.Globalization;

namespace FluentWorkspace.UI;

/// <summary>The interval an entry occupies, from <see cref="Start"/> up to but not including <see cref="End"/>. All-day entries cover whole days.</summary>
internal readonly record struct EntrySpan(DateTime Start, DateTime End)
{
    public DateOnly FirstDay => DateOnly.FromDateTime(Start);
    public DateOnly LastDay => End > Start ? DateOnly.FromDateTime(End.AddTicks(-1)) : FirstDay;
    public TimeSpan Length => End - Start;
    public int Days => LastDay.DayNumber - FirstDay.DayNumber + 1;
}

/// <summary>A timed entry clipped to one day, placed in one of <see cref="Columns"/> side-by-side columns.</summary>
internal sealed record TimedBlock(CalendarEntry Entry, DateTime Start, DateTime End, int Column, int Columns, bool ContinuesBefore, bool ContinuesAfter);

/// <summary>An entry drawn as a bar across <see cref="Span"/> day columns starting at <see cref="Column"/>, on row <see cref="Lane"/>.</summary>
internal sealed record CalendarBar(CalendarEntry Entry, int Column, int Span, int Lane, bool ContinuesBefore, bool ContinuesAfter);

/// <summary>Layout and wording for <see cref="Components.WorkspaceCalendar"/>.</summary>
internal static class CalendarMath
{
    public static EntrySpan Span(CalendarEntry entry)
    {
        if (entry.AllDay)
        {
            var first = entry.Start.Date;
            var last = entry.End.Date < first ? first : entry.End.Date;
            return new(first, last.AddDays(1));
        }
        return new(entry.Start, entry.End < entry.Start ? entry.Start : entry.End);
    }

    /// <summary>All-day entries and timed entries lasting a day or more are drawn as bars rather than in the time grid.</summary>
    public static bool IsBar(CalendarEntry entry) => entry.AllDay || Span(entry).Length >= TimeSpan.FromDays(1);

    public static bool Touches(EntrySpan span, DateOnly first, DateOnly last) => span.FirstDay <= last && span.LastDay >= first;

    public static DateOnly WeekStart(DateOnly date, DayOfWeek firstDay) =>
        date.AddDays(-(((int)date.DayOfWeek - (int)firstDay + 7) % 7));

    /// <summary>The dates shown by a view. Month views cover whole weeks around the month.</summary>
    public static (DateOnly First, DateOnly Last) Range(CalendarView view, DateOnly anchor, DayOfWeek firstDay, int agendaDays)
    {
        switch (view)
        {
            case CalendarView.Month:
                var monthStart = new DateOnly(anchor.Year, anchor.Month, 1);
                return (WeekStart(monthStart, firstDay), WeekStart(monthStart.AddMonths(1).AddDays(-1), firstDay).AddDays(6));
            case CalendarView.Week:
                var start = WeekStart(anchor, firstDay);
                return (start, start.AddDays(6));
            case CalendarView.Day:
                return (anchor, anchor);
            default:
                return (anchor, anchor.AddDays(Math.Max(1, agendaDays) - 1));
        }
    }

    public static DateOnly Move(CalendarView view, DateOnly anchor, int step, int agendaDays) => view switch
    {
        CalendarView.Month => anchor.AddMonths(step),
        CalendarView.Week => anchor.AddDays(7 * step),
        CalendarView.Day => anchor.AddDays(step),
        _ => anchor.AddDays(Math.Max(1, agendaDays) * step)
    };

    /// <summary>
    /// Clips timed entries (not bars) to <paramref name="day"/> and assigns side-by-side columns to overlapping entries.
    /// Entries shorter than <paramref name="minLength"/> are treated as that long so their labels do not collide.
    /// </summary>
    public static IReadOnlyList<TimedBlock> DayBlocks(IEnumerable<CalendarEntry> entries, DateOnly day, TimeSpan minLength)
    {
        var dayStart = day.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var items = new List<(CalendarEntry Entry, DateTime Start, DateTime End, DateTime VisualEnd, bool Before, bool After)>();
        foreach (var entry in entries)
        {
            if (IsBar(entry)) continue;
            var span = Span(entry);
            var inDay = span.Length == TimeSpan.Zero ? span.Start >= dayStart && span.Start < dayEnd : span.Start < dayEnd && span.End > dayStart;
            if (!inDay) continue;
            var start = span.Start < dayStart ? dayStart : span.Start;
            var end = span.End > dayEnd ? dayEnd : span.End;
            var visualEnd = end - start < minLength ? start + minLength : end;
            var before = span.Start < dayStart;
            var after = span.End > dayEnd;
            items.Add((entry, start, end, visualEnd, before, after));
        }

        items.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start)
            : a.End != b.End ? b.End.CompareTo(a.End)
            : string.CompareOrdinal(a.Entry.Title, b.Entry.Title));

        var result = new List<TimedBlock>(items.Count);
        var cluster = new List<(int Item, int Column)>();
        var columnEnds = new List<DateTime>();
        var clusterEnd = DateTime.MinValue;

        void Flush()
        {
            foreach (var (index, column) in cluster)
            {
                var item = items[index];
                result.Add(new TimedBlock(item.Entry, item.Start, item.End, column, columnEnds.Count, item.Before, item.After));
            }
            cluster.Clear();
            columnEnds.Clear();
        }

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (cluster.Count > 0 && item.Start >= clusterEnd) Flush();
            var column = columnEnds.FindIndex(end => end <= item.Start);
            if (column < 0)
            {
                column = columnEnds.Count;
                columnEnds.Add(item.VisualEnd);
            }
            else
            {
                columnEnds[column] = item.VisualEnd;
            }
            if (cluster.Count == 0 || item.VisualEnd > clusterEnd) clusterEnd = item.VisualEnd;
            cluster.Add((i, column));
        }
        Flush();
        return result;
    }

    /// <summary>Packs entries touching the <paramref name="days"/> days from <paramref name="first"/> into the lowest free lanes.</summary>
    public static IReadOnlyList<CalendarBar> Bars(IEnumerable<CalendarEntry> entries, DateOnly first, int days)
    {
        var last = first.AddDays(days - 1);
        var items = entries
            .Select(entry => (Entry: entry, Span: Span(entry)))
            .Where(x => Touches(x.Span, first, last))
            .Select(x =>
            {
                var from = x.Span.FirstDay < first ? first : x.Span.FirstDay;
                var to = x.Span.LastDay > last ? last : x.Span.LastDay;
                return (x.Entry, x.Span, Column: from.DayNumber - first.DayNumber, Width: to.DayNumber - from.DayNumber + 1);
            })
            .OrderBy(x => x.Column)
            .ThenByDescending(x => x.Width)
            .ThenBy(x => x.Entry.AllDay ? 0 : 1)
            .ThenBy(x => x.Span.Start)
            .ThenBy(x => x.Entry.Title, StringComparer.Ordinal);

        var lanes = new List<bool[]>();
        var result = new List<CalendarBar>();
        foreach (var item in items)
        {
            var lane = lanes.FindIndex(used => !used.AsSpan(item.Column, item.Width).Contains(true));
            if (lane < 0)
            {
                lane = lanes.Count;
                lanes.Add(new bool[days]);
            }
            lanes[lane].AsSpan(item.Column, item.Width).Fill(true);
            result.Add(new CalendarBar(item.Entry, item.Column, item.Width, lane, item.Span.FirstDay < first, item.Span.LastDay > last));
        }
        return result;
    }

    /// <summary>Widens <paramref name="firstHour"/>..<paramref name="lastHour"/> so every block is visible.</summary>
    public static (int First, int Last) HourRange(IEnumerable<TimedBlock> blocks, int firstHour, int lastHour, TimeSpan minLength)
    {
        var first = Math.Clamp(firstHour, 0, 23);
        var last = Math.Clamp(lastHour, first + 1, 24);
        foreach (var block in blocks)
        {
            var dayStart = block.Start.Date;
            var start = (block.Start - dayStart).TotalHours;
            var end = Math.Min(24, (Max(block.End, block.Start + minLength) - dayStart).TotalHours);
            first = Math.Min(first, (int)Math.Floor(start));
            last = Math.Max(last, (int)Math.Ceiling(end));
        }
        return (first, Math.Min(24, Math.Max(last, first + 1)));
    }

    /// <summary>Short duration such as "15 min", "1 h 30 min", "3 days" or "2 weeks". Empty for zero.</summary>
    public static string Duration(TimeSpan span)
    {
        if (span <= TimeSpan.Zero) return "";
        var minutes = (long)Math.Round(span.TotalMinutes);
        if (minutes < 1) return "<1 min";
        if (minutes < 60) return $"{minutes} min";
        if (minutes < 24 * 60) return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
        var hours = (long)Math.Round(span.TotalHours);
        return hours % 24 == 0 ? Days(hours / 24) : $"{Plural(hours / 24, "day")} {hours % 24} h";
    }

    /// <summary>"1 day", "4 days", "1 week", "2 weeks".</summary>
    public static string Days(long days) => days > 0 && days % 7 == 0 ? Plural(days / 7, "week") : Plural(days, "day");

    /// <summary>Full description of when an entry happens, for assistive technology and the details panel.</summary>
    public static string When(CalendarEntry entry, CultureInfo culture)
    {
        var span = Span(entry);
        if (entry.AllDay)
        {
            return span.Days == 1
                ? $"{LongDate(span.FirstDay, culture)}, all day"
                : $"{LongDate(span.FirstDay, culture)} to {LongDate(span.LastDay, culture)}, all day, {Days(span.Days)}";
        }
        if (span.Length == TimeSpan.Zero) return $"{LongDate(span.FirstDay, culture)}, {Time(span.Start, culture)}";
        if (span.FirstDay == span.LastDay)
            return $"{LongDate(span.FirstDay, culture)}, {Time(span.Start, culture)} to {Time(span.End, culture)}, {Duration(span.Length)}";
        return $"{LongDate(span.FirstDay, culture)} {Time(span.Start, culture)} to {LongDate(DateOnly.FromDateTime(span.End), culture)} {Time(span.End, culture)}, {Duration(span.Length)}";
    }

    /// <summary>Hour label for the time grid: "9 AM" for 12-hour cultures, "09:00" for 24-hour cultures.</summary>
    public static string HourLabel(int hour, CultureInfo culture)
    {
        var time = new DateTime(2000, 1, 1).AddHours(hour % 24);
        return culture.DateTimeFormat.ShortTimePattern.Contains('H')
            ? time.ToString("HH:mm", culture)
            : time.ToString(string.IsNullOrEmpty(culture.DateTimeFormat.AMDesignator) ? "h:mm" : "h tt", culture);
    }

    public static string Time(DateTime value, CultureInfo culture) => value.ToString("t", culture);
    public static string LongDate(DateOnly value, CultureInfo culture) => value.ToString("D", culture);

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
    private static string Plural(long n, string unit) => n == 1 ? $"1 {unit}" : $"{n} {unit}s";
}
