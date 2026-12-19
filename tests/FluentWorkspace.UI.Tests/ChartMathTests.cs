namespace FluentWorkspace.UI.Tests;

public class ChartMathTests
{
    [Theory]
    [InlineData(33.333333, "33.33")]
    [InlineData(-0.5, "-0.5")]
    [InlineData(100, "100")]
    public void Num_formats_invariant_numbers_with_two_decimals(double value, string expected) =>
        Assert.Equal(expected, ChartMath.Num(value));

    [Fact]
    public void Display_shows_a_dash_for_non_finite_values() =>
        Assert.Equal("—", ChartMath.Display(double.NaN, null));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(5, 6)]
    [InlineData(6, 1)]
    [InlineData(7, 2)]
    public void SeriesColor_cycles_through_six_tokens(int index, int token) =>
        Assert.Equal($"--fw-c:var(--fw-chart-{token},var(--chart-{token}))", ChartMath.SeriesColor(index));

    [Fact]
    public void Sparkline_returns_null_without_finite_values()
    {
        Assert.Null(ChartMath.Sparkline([]));
        Assert.Null(ChartMath.Sparkline([double.NaN, double.PositiveInfinity]));
    }

    [Fact]
    public void Sparkline_maps_min_to_bottom_and_max_to_top_within_padding()
    {
        var geometry = ChartMath.Sparkline([0, 10])!;

        Assert.Equal("M0 29L100 3", geometry.Line);
        Assert.Equal("M0 32L0 29L100 3L100 32Z", geometry.Area);
        Assert.Equal((100d, 3d), (geometry.LastX, geometry.LastY));
        Assert.Equal((0d, 10d, 0d, 10d, 2), (geometry.First, geometry.Last, geometry.Min, geometry.Max, geometry.Count));
    }

    [Fact]
    public void Sparkline_supports_negative_values_and_draws_flat_series_in_the_middle()
    {
        Assert.Equal("M0 29L100 3", ChartMath.Sparkline([-2, 2])!.Line);
        Assert.Equal("M0 16L50 16L100 16", ChartMath.Sparkline([5, 5, 5])!.Line);
    }

    [Fact]
    public void Sparkline_draws_a_single_value_across_the_full_width()
    {
        var geometry = ChartMath.Sparkline([7])!;

        Assert.Equal("M0 16L100 16", geometry.Line);
        Assert.Equal((100d, 16d), (geometry.LastX, geometry.LastY));
    }

    [Fact]
    public void Sparkline_leaves_gaps_for_non_finite_values()
    {
        var geometry = ChartMath.Sparkline([1, double.NaN, 3, 2])!;

        Assert.Equal("M0 29M66.67 3L100 16", geometry.Line);
        Assert.Equal("M66.67 32L66.67 3L100 16L100 32Z", geometry.Area);
        Assert.Equal((1d, 2d, 3), (geometry.First, geometry.Last, geometry.Count));
    }

    [Fact]
    public void DonutArcs_split_100_units_with_gaps_between_visible_arcs()
    {
        var arcs = ChartMath.DonutArcs([1, 1, 2], gap: 1);

        Assert.Equal([new DonutArc(0.5, 24, 25), new DonutArc(25.5, 24, 25), new DonutArc(50.5, 49, 50)], arcs);
    }

    [Fact]
    public void DonutArcs_treat_invalid_values_as_zero_and_omit_the_gap_for_a_single_arc()
    {
        var arcs = ChartMath.DonutArcs([0, 5, double.NaN, -1]);

        Assert.Equal([new DonutArc(0, 0, 0), new DonutArc(0, 100, 100), new DonutArc(100, 0, 0), new DonutArc(100, 0, 0)], arcs);
    }

    [Fact]
    public void DonutArcs_keep_tiny_slices_visible_and_return_zero_arcs_for_a_zero_total()
    {
        var tiny = ChartMath.DonutArcs([1, 999], gap: 1)[0];

        Assert.True(tiny.Length > 0);
        Assert.Equal(0.1, tiny.Percent, 6);
        Assert.All(ChartMath.DonutArcs([0, -3]), a => Assert.Equal(new DonutArc(0, 0, 0), a));
    }

    [Fact]
    public void Polar_starts_at_twelve_o_clock_and_runs_clockwise()
    {
        var top = ChartMath.Polar(0, 4, 1, 100, 100, 78);
        var right = ChartMath.Polar(1, 4, 1, 100, 100, 78);
        var halfBottom = ChartMath.Polar(2, 4, 0.5, 100, 100, 78);

        Assert.Equal(100, top.X, 6); Assert.Equal(22, top.Y, 6);
        Assert.Equal(178, right.X, 6); Assert.Equal(100, right.Y, 6);
        Assert.Equal(100, halfBottom.X, 6); Assert.Equal(139, halfBottom.Y, 6);
    }

    [Theory]
    [InlineData(0, 10, 0)]
    [InlineData(-1, 10, 0)]
    [InlineData(double.NaN, 10, 0)]
    [InlineData(5, 0, 0)]
    [InlineData(1, 10, 1)]
    [InlineData(2.5, 10, 1)]
    [InlineData(2.6, 10, 2)]
    [InlineData(7.5, 10, 3)]
    [InlineData(10, 10, 4)]
    [InlineData(20, 10, 4)]
    public void HeatLevel_buckets_values_into_four_levels(double value, double max, int level) =>
        Assert.Equal(level, ChartMath.HeatLevel(value, max));

    [Fact]
    public void CalendarHeatmap_aligns_columns_to_the_first_day_of_week()
    {
        var end = new DateOnly(2026, 6, 30); // Tuesday

        Assert.Equal(new DateOnly(2026, 6, 22), ChartMath.CalendarHeatmap([], end, 2, DayOfWeek.Monday).Start);
        Assert.Equal(new DateOnly(2026, 6, 21), ChartMath.CalendarHeatmap([], end, 2, DayOfWeek.Sunday).Start);
        Assert.Equal(new DateOnly(2026, 6, 30), ChartMath.CalendarHeatmap([], end, 1, DayOfWeek.Tuesday).Start);
    }

    [Fact]
    public void CalendarHeatmap_sums_duplicates_and_ignores_out_of_range_and_non_positive_values()
    {
        var end = new DateOnly(2026, 6, 30);
        HeatmapDay[] days =
        [
            new(new(2026, 6, 22), 4), new(new(2026, 6, 29), 2), new(new(2026, 6, 29), 2), new(end, 1),
            new(new(2026, 6, 23), -5), new(new(2026, 6, 24), double.NaN), new(new(2026, 7, 1), 9), new(new(2026, 6, 10), 7)
        ];

        var layout = ChartMath.CalendarHeatmap(days, end, 2, DayOfWeek.Monday);

        Assert.Equal(3, layout.Values.Count);
        Assert.Equal(4, layout.Values[new(2026, 6, 29)]);
        Assert.Equal((4d, 9d, 3), (layout.Max, layout.Total, layout.ActiveDays));
        Assert.Equal(new DateOnly(2026, 6, 22), layout.PeakDate);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(99, 53)]
    public void CalendarHeatmap_clamps_weeks(int weeks, int expected) =>
        Assert.Equal(expected, ChartMath.CalendarHeatmap([], new DateOnly(2026, 6, 30), weeks, DayOfWeek.Monday).Weeks);

    [Fact]
    public void CalendarHeatmap_without_values_has_no_peak()
    {
        var layout = ChartMath.CalendarHeatmap([], new DateOnly(2026, 6, 30), 4, DayOfWeek.Monday);

        Assert.Null(layout.PeakDate);
        Assert.Equal((0d, 0d, 0), (layout.Max, layout.Total, layout.ActiveDays));
    }
}
