using System.Globalization;

namespace FluentWorkspace.UI;

internal sealed record SparklineGeometry(string Line, string Area, double LastX, double LastY, double First, double Last, double Min, double Max, int Count);

internal sealed record DonutArc(double Offset, double Length, double Percent);

internal sealed record HeatmapLayout(DateOnly Start, DateOnly End, int Weeks, IReadOnlyDictionary<DateOnly, double> Values, double Max, double Total, int ActiveDays, DateOnly? PeakDate);

/// <summary>Geometry for the SVG and CSS charts. Coordinates use the invariant culture; display text uses the current culture.</summary>
internal static class ChartMath
{
    public const int SeriesColors = 6;

    /// <summary>Formats an SVG coordinate or CSS number.</summary>
    public static string Num(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Formats a value for people.</summary>
    public static string Display(double value, string? format) =>
        double.IsFinite(value) ? value.ToString(string.IsNullOrWhiteSpace(format) ? "0.##" : format, CultureInfo.CurrentCulture) : "—";

    /// <summary>CSS custom property for the series colour at <paramref name="index"/>, cycling through the chart tokens.</summary>
    public static string SeriesColor(int index)
    {
        var n = index % SeriesColors + 1;
        return $"--fw-c:var(--fw-chart-{n},var(--chart-{n}))";
    }

    public static double Positive(double value) => double.IsFinite(value) && value > 0 ? value : 0;

    /// <summary>
    /// Builds a line and area path in a <paramref name="width"/> x <paramref name="height"/> box. Non-finite values leave gaps.
    /// Returns null when no value is finite.
    /// </summary>
    public static SparklineGeometry? Sparkline(IReadOnlyList<double> values, double width = 100, double height = 32, double pad = 3)
    {
        var finite = values.Where(double.IsFinite).ToArray();
        if (finite.Length == 0) return null;

        double min = finite.Min(), max = finite.Max();
        double Y(double v) => max == min ? height / 2 : pad + (max - v) / (max - min) * (height - 2 * pad);

        if (values.Count == 1)
        {
            var y = Y(values[0]);
            return new($"M0 {Num(y)}L{Num(width)} {Num(y)}", $"M0 {Num(height)}L0 {Num(y)}L{Num(width)} {Num(y)}L{Num(width)} {Num(height)}Z",
                width, y, values[0], values[0], min, max, 1);
        }

        double X(int i) => i * width / (values.Count - 1);
        var line = new System.Text.StringBuilder();
        var area = new System.Text.StringBuilder();
        var segment = new List<(double X, double Y)>();
        double lastX = 0, lastY = 0;

        void Flush()
        {
            if (segment.Count >= 2)
            {
                area.Append($"M{Num(segment[0].X)} {Num(height)}");
                foreach (var (x, y) in segment) area.Append($"L{Num(x)} {Num(y)}");
                area.Append($"L{Num(segment[^1].X)} {Num(height)}Z");
            }
            segment.Clear();
        }

        for (var i = 0; i < values.Count; i++)
        {
            if (!double.IsFinite(values[i])) { Flush(); continue; }
            var point = (X: X(i), Y: Y(values[i]));
            line.Append(segment.Count == 0 ? 'M' : 'L').Append($"{Num(point.X)} {Num(point.Y)}");
            segment.Add(point);
            (lastX, lastY) = point;
        }
        Flush();

        return new(line.ToString(), area.ToString(), lastX, lastY, finite[0], finite[^1], min, max, finite.Length);
    }

    /// <summary>
    /// Splits a circle with a circumference of 100 into arcs, leaving <paramref name="gap"/> between visible arcs.
    /// Negative or non-finite values count as zero; returns zero-length arcs when the total is zero.
    /// </summary>
    public static IReadOnlyList<DonutArc> DonutArcs(IReadOnlyList<double> values, double gap = 1)
    {
        var clean = values.Select(Positive).ToArray();
        var total = clean.Sum();
        if (total <= 0) return clean.Select(_ => new DonutArc(0, 0, 0)).ToArray();

        var visible = clean.Count(v => v > 0);
        var arcs = new DonutArc[clean.Length];
        double offset = 0;
        for (var i = 0; i < clean.Length; i++)
        {
            var share = clean[i] / total * 100;
            var trim = visible > 1 && share > 0 ? Math.Min(gap, share / 2) : 0;
            arcs[i] = new(offset + trim / 2, share - trim, share);
            offset += share;
        }
        return arcs;
    }

    /// <summary>Point on spoke <paramref name="index"/> of <paramref name="count"/>, starting at 12 o'clock and running clockwise.</summary>
    public static (double X, double Y) Polar(int index, int count, double ratio, double cx, double cy, double radius)
    {
        var angle = -Math.PI / 2 + 2 * Math.PI * index / count;
        return (cx + radius * ratio * Math.Cos(angle), cy + radius * ratio * Math.Sin(angle));
    }

    /// <summary>Intensity level 0 (none) to 4 (at or near <paramref name="max"/>).</summary>
    public static int HeatLevel(double value, double max) =>
        !double.IsFinite(value) || value <= 0 || !double.IsFinite(max) || max <= 0 ? 0 : Math.Clamp((int)Math.Ceiling(value / max * 4), 1, 4);

    /// <summary>
    /// Lays out <paramref name="weeks"/> week columns ending with the week containing <paramref name="end"/>.
    /// Days outside the range and non-positive values are ignored; values on the same date are summed.
    /// </summary>
    public static HeatmapLayout CalendarHeatmap(IReadOnlyList<HeatmapDay> days, DateOnly end, int weeks, DayOfWeek firstDayOfWeek)
    {
        weeks = Math.Clamp(weeks, 1, 53);
        var lastWeekStart = end.AddDays(-(((int)end.DayOfWeek - (int)firstDayOfWeek + 7) % 7));
        var start = lastWeekStart.AddDays(-7 * (weeks - 1));

        var values = days
            .Where(d => d.Date >= start && d.Date <= end && Positive(d.Value) > 0)
            .GroupBy(d => d.Date)
            .ToDictionary(g => g.Key, g => g.Sum(d => d.Value));

        var max = values.Count == 0 ? 0 : values.Values.Max();
        DateOnly? peak = values.Count == 0 ? null : values.Where(v => v.Value == max).Min(v => v.Key);
        return new(start, end, weeks, values, max, values.Values.Sum(), values.Count, peak);
    }
}
