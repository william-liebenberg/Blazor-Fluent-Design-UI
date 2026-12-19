using System.Globalization;
using FluentWorkspace.UI.Components;

namespace FluentWorkspace.UI.ComponentTests;

public class ChartComponentTests : WorkspaceTestContext
{
    private static readonly DateOnly End = new(2026, 6, 30); // Tuesday

    public ChartComponentTests()
    {
        // Pins date and number formatting; restored in DisposeAsyncCore.
        _culture = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
    }

    private readonly (CultureInfo Culture, CultureInfo UICulture) _culture;

    protected override ValueTask DisposeAsyncCore()
    {
        (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = _culture;
        return base.DisposeAsyncCore();
    }

    // Sparkline

    [Fact]
    public void Sparkline_draws_the_series_and_summarises_it()
    {
        var cut = Render<Sparkline>(p => p.Add(x => x.Values, [10, 20, 15]).Add(x => x.Label, "Visits"));

        var root = cut.Find(".fw-sparkline");
        Assert.Equal("img", root.GetAttribute("role"));
        Assert.Equal("Visits: 10 to 15, low 10, high 20", root.GetAttribute("aria-label"));
        Assert.Equal("M0 29L50 3L100 16", cut.Find(".fw-sparkline-line").GetAttribute("d"));
        Assert.Equal("left:100%;top:50%", cut.Find(".fw-sparkline-dot").GetAttribute("style"));
        Assert.Equal($"url(#{cut.Find("linearGradient").Id})", cut.Find(".fw-sparkline-area").GetAttribute("fill"));
    }

    [Fact]
    public void Sparkline_formats_values_hides_the_area_on_request_and_clamps_height()
    {
        var cut = Render<Sparkline>(p => p
            .Add(x => x.Values, [10, 15])
            .Add(x => x.Label, "Rate")
            .Add(x => x.ValueFormat, "0'%'")
            .Add(x => x.ShowArea, false)
            .Add(x => x.Height, 1000));

        Assert.Equal("Rate: 10% to 15%, low 10%, high 15%", cut.Find(".fw-sparkline").GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll(".fw-sparkline-area"));
        Assert.Empty(cut.FindAll("linearGradient"));
        Assert.Equal("--fw-spark-h:240px", cut.Find(".fw-sparkline").GetAttribute("style"));
    }

    [Fact]
    public void Sparkline_without_finite_values_renders_an_accessible_empty_state()
    {
        var cut = Render<Sparkline>(p => p.Add(x => x.Values, [double.NaN]).Add(x => x.Label, "Visits"));

        Assert.Equal("Visits: no data", cut.Find(".fw-sparkline-empty").GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll("svg"));
    }

    // DonutChartCard

    private IRenderedComponent<DonutChartCard> RenderDonut() => Render<DonutChartCard>(p => p
        .Add(x => x.Title, "Traffic")
        .Add(x => x.TotalLabel, "visits")
        .Add(x => x.Segments, [new ChartSegment("Search", 3), new ChartSegment("Direct", 1), new ChartSegment("Broken", -4)]));

    [Fact]
    public void DonutChartCard_renders_positive_segments_a_full_legend_and_a_summary()
    {
        var cut = RenderDonut();

        var segments = cut.FindAll(".fw-donut-segment");
        Assert.Equal(2, segments.Count);
        Assert.Contains("--fw-chart-1", segments[0].GetAttribute("style"));
        Assert.Contains("--fw-len:74;--fw-off:-0.5", segments[0].GetAttribute("style"));
        Assert.Contains("--fw-chart-2", segments[1].GetAttribute("style"));
        Assert.Equal(["Search", "Direct", "Broken"], cut.FindAll(".fw-legend-label").Select(e => e.TextContent));
        Assert.Equal(["3 75%", "1 25%", "0 0%"], cut.FindAll(".fw-legend-value").Select(e => e.TextContent));
        Assert.Equal("Traffic: Search 3 (75%), Direct 1 (25%), Broken 0 (0%). visits 4", cut.Find(".fw-donut-figure").GetAttribute("aria-label"));
        Assert.Equal("4", cut.Find(".fw-donut-center strong").TextContent);
        Assert.Equal("visits", cut.Find(".fw-donut-center span").TextContent);
    }

    [Fact]
    public void DonutChartCard_highlights_a_segment_from_the_ring_or_the_legend()
    {
        var cut = RenderDonut();

        cut.FindAll(".fw-donut-segment")[1].MouseEnter(new());
        Assert.Contains("has-active", cut.Find(".fw-donut").ClassList);
        Assert.Contains("active", cut.FindAll(".fw-donut-segment")[1].ClassList);
        Assert.Equal("1", cut.Find(".fw-donut-center strong").TextContent);
        Assert.Equal("Direct · 25%", cut.Find(".fw-donut-center span").TextContent);

        cut.FindAll(".fw-donut-segment")[1].MouseLeave(new());
        Assert.DoesNotContain("has-active", cut.Find(".fw-donut").ClassList);
        Assert.Equal("4", cut.Find(".fw-donut-center strong").TextContent);

        cut.FindAll(".fw-chart-legend li")[0].MouseEnter(new());
        Assert.Contains("active", cut.FindAll(".fw-donut-segment")[0].ClassList);
        Assert.Equal("Search · 75%", cut.Find(".fw-donut-center span").TextContent);
    }

    [Fact]
    public void DonutChartCard_shows_empty_text_when_the_total_is_zero()
    {
        var cut = Render<DonutChartCard>(p => p
            .Add(x => x.Segments, [new ChartSegment("A", 0), new ChartSegment("B", double.NaN)])
            .Add(x => x.EmptyText, "Nothing yet"));

        Assert.Equal("Nothing yet", cut.Find(".fw-chart-empty").TextContent);
        Assert.Empty(cut.FindAll("svg"));
    }

    // RadarChartCard

    private IRenderedComponent<RadarChartCard> RenderRadar(double? max = 10) => Render<RadarChartCard>(p => p
        .Add(x => x.Title, "Fit")
        .Add(x => x.Axes, ["Speed", "Range", "Comfort", "Price"])
        .Add(x => x.Max, max)
        .Add(x => x.Series, [new ChartSeries("A", [10, 5, -2, 30]), new ChartSeries("B", [4, 4])]));

    [Fact]
    public void RadarChartCard_draws_rings_spokes_and_clamped_series_polygons()
    {
        var cut = RenderRadar();

        Assert.Equal(4, cut.FindAll(".fw-radar-ring").Count);
        Assert.Equal(4, cut.FindAll(".fw-radar-spoke").Count);
        var series = cut.FindAll(".fw-radar-series");
        Assert.Equal(2, series.Count);
        Assert.Equal("100,22 139,100 100,100 22,100", series[0].QuerySelector("polygon")!.GetAttribute("points"));
        Assert.DoesNotContain("dashed", series[0].ClassList);
        Assert.Contains("dashed", series[1].ClassList);
        Assert.Equal(4, series[0].QuerySelectorAll("circle").Length);
        Assert.Equal("A · Range: 5", series[0].QuerySelectorAll("circle title")[1].TextContent);
        Assert.Equal(["Speed", "Range", "Comfort", "Price"], cut.FindAll(".fw-radar-label").Select(e => e.TextContent));
        Assert.Equal("Scale 0–10", cut.Find(".fw-radar-scale").TextContent);
    }

    [Fact]
    public void RadarChartCard_provides_a_data_table_for_assistive_technology()
    {
        var cut = RenderRadar();

        var table = cut.Find("table.fw-sr-only");
        Assert.Equal("Fit", table.QuerySelector("caption")!.TextContent);
        Assert.Equal(["A", "B"], table.QuerySelectorAll("thead th").Select(e => e.TextContent));
        Assert.Equal(["Speed", "Range", "Comfort", "Price"], table.QuerySelectorAll("tbody th").Select(e => e.TextContent));
        Assert.Equal(["10", "4", "5", "4", "-2", "—", "30", "—"], table.QuerySelectorAll("tbody td").Select(e => e.TextContent));
        Assert.Equal("true", cut.Find(".fw-radar-figure").GetAttribute("aria-hidden"));
    }

    [Fact]
    public void RadarChartCard_defaults_max_to_the_largest_value_and_highlights_a_series()
    {
        var cut = RenderRadar(max: null);

        Assert.Equal("Scale 0–30", cut.Find(".fw-radar-scale").TextContent);

        cut.FindAll(".fw-chart-legend li")[1].MouseEnter(new());
        Assert.Contains("has-active", cut.Find(".fw-radar").ClassList);
        Assert.Contains("active", cut.FindAll(".fw-radar-series")[1].ClassList);
        cut.FindAll(".fw-chart-legend li")[1].MouseLeave(new());
        Assert.DoesNotContain("has-active", cut.Find(".fw-radar").ClassList);
    }

    [Fact]
    public void RadarChartCard_needs_three_axes_and_a_series()
    {
        var twoAxes = Render<RadarChartCard>(p => p.Add(x => x.Axes, ["A", "B"]).Add(x => x.Series, [new ChartSeries("S", [1, 2])]));
        var noSeries = Render<RadarChartCard>(p => p.Add(x => x.Axes, ["A", "B", "C"]).Add(x => x.EmptyText, "Nothing to compare"));

        Assert.NotNull(twoAxes.Find(".fw-chart-empty"));
        Assert.Empty(twoAxes.FindAll("svg"));
        Assert.Equal("Nothing to compare", noSeries.Find(".fw-chart-empty").TextContent);
    }

    // TimelineCard

    [Fact]
    public void TimelineCard_renders_entries_with_state_text_and_markers()
    {
        var cut = Render<TimelineCard>(p => p.Add(x => x.Items,
        [
            new TimelineItem("Kick-off", "3 Mar", "Scope agreed", TimelineItemState.Completed),
            new TimelineItem("Build", "Now", State: TimelineItemState.Current),
            new TimelineItem("Sign-off", "14 Apr", State: TimelineItemState.Attention),
            new TimelineItem("Launch", "28 Apr")
        ]));

        var items = cut.FindAll(".fw-timeline-item");
        Assert.Equal(["completed", "current", "attention", "upcoming"], items.Select(i => i.ClassList.Last()));
        Assert.Equal(["Completed", "In progress", "Needs attention", "Upcoming"], cut.FindAll(".fw-timeline-state").Select(e => e.TextContent));
        Assert.Equal(["✓", "", "!", ""], cut.FindAll(".fw-timeline-marker").Select(e => e.TextContent));
        Assert.Equal("step", Assert.Single(cut.FindAll("[aria-current]")).GetAttribute("aria-current"));
        Assert.Equal("Build", cut.Find("[aria-current] .fw-timeline-title").TextContent);
        Assert.Equal(["Scope agreed"], cut.FindAll(".fw-timeline-body p").Select(e => e.TextContent));
        Assert.Equal("ol", cut.Find(".fw-timeline").LocalName);
    }

    [Fact]
    public void TimelineCard_shows_empty_text_without_items()
    {
        var cut = Render<TimelineCard>(p => p.Add(x => x.EmptyText, "No milestones"));

        Assert.Equal("No milestones", cut.Find(".fw-chart-empty").TextContent);
        Assert.Empty(cut.FindAll(".fw-timeline"));
    }

    // CalendarHeatmapCard

    private IRenderedComponent<CalendarHeatmapCard> RenderHeatmap(DayOfWeek? firstDay = DayOfWeek.Monday) => Render<CalendarHeatmapCard>(p => p
        .Add(x => x.Title, "Commits")
        .Add(x => x.Unit, "commits")
        .Add(x => x.EndDate, End)
        .Add(x => x.Weeks, 2)
        .Add(x => x.FirstDayOfWeek, firstDay)
        .Add(x => x.Days, [new HeatmapDay(new(2026, 6, 22), 4), new HeatmapDay(new(2026, 6, 29), 2), new HeatmapDay(new(2026, 6, 29), 2), new HeatmapDay(End, 1), new HeatmapDay(new(2026, 7, 1), 9)]));

    [Fact]
    public void CalendarHeatmapCard_lays_out_weeks_as_columns_and_weekdays_as_rows()
    {
        var cut = RenderHeatmap();

        var rows = cut.FindAll("tbody tr");
        Assert.Equal(7, rows.Count);
        Assert.Equal(["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"], cut.FindAll("tbody th").Select(e => e.TextContent));
        Assert.Contains("fw-sr-only", cut.FindAll("tbody th span")[0].ClassList);
        Assert.Null(cut.FindAll("tbody th span")[1].GetAttribute("class"));
        Assert.Equal(["", "Jul"], cut.FindAll("thead th").Select(e => e.TextContent));
        Assert.Equal(9, cut.FindAll("td.fw-heat-cell:not(.out)").Count);
        Assert.Equal(5, cut.FindAll("td.fw-heat-cell.out").Count);
        Assert.Equal("--fw-weeks:2", cut.Find("table").GetAttribute("style"));
    }

    [Fact]
    public void CalendarHeatmapCard_levels_and_labels_each_day()
    {
        var cut = RenderHeatmap();

        var monday = cut.FindAll("tbody tr")[0].QuerySelectorAll("td");
        Assert.Equal("4", monday[0].QuerySelector(".fw-heat-box")!.GetAttribute("data-level"));
        Assert.Equal("4 commits on Monday, June 22, 2026", monday[0].GetAttribute("title"));
        Assert.Equal("4 commits on Monday, June 29, 2026", monday[1].QuerySelector(".fw-sr-only")!.TextContent);
        Assert.Equal("1", cut.FindAll("tbody tr")[1].QuerySelectorAll(".fw-heat-box")[1].GetAttribute("data-level"));
        Assert.Equal("0", cut.FindAll("tbody tr")[1].QuerySelectorAll(".fw-heat-box")[0].GetAttribute("data-level"));
        Assert.Equal("9 commits · 3 active days · busiest June 22 (4)", cut.Find(".fw-heatmap-footer p").TextContent);
        Assert.Equal("Commits, Monday, June 22, 2026 to Tuesday, June 30, 2026. 9 commits · 3 active days · busiest June 22 (4)", cut.Find("caption").TextContent);
        Assert.Equal(5, cut.FindAll(".fw-heatmap-scale .fw-heat-box").Count);
    }

    [Fact]
    public void CalendarHeatmapCard_defaults_the_first_day_to_the_current_culture()
    {
        var cut = RenderHeatmap(firstDay: null);

        Assert.Equal("Sun", cut.FindAll("tbody th")[0].TextContent);
    }

    [Fact]
    public void CalendarHeatmapCard_handles_missing_data()
    {
        var empty = Render<CalendarHeatmapCard>(p => p.Add(x => x.EmptyText, "No commits yet"));
        var quiet = Render<CalendarHeatmapCard>(p => p.Add(x => x.EndDate, End).Add(x => x.Unit, "commits"));

        Assert.Equal("No commits yet", empty.Find(".fw-chart-empty").TextContent);
        Assert.Empty(empty.FindAll("table"));
        Assert.Equal("No commits in this period", quiet.Find(".fw-heatmap-footer p").TextContent);
        Assert.All(quiet.FindAll("td.fw-heat-cell:not(.out) .fw-heat-box"), b => Assert.Equal("0", b.GetAttribute("data-level")));
        Assert.Equal(26, quiet.FindAll("thead th").Count);
    }
}
