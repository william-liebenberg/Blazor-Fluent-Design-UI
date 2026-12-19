using FluentWorkspace.UI.Components;

namespace FluentWorkspace.UI.ComponentTests;

public class DashboardComponentTests : WorkspaceTestContext
{
    [Fact]
    public void MetricCard_renders_title_value_and_description()
    {
        var cut = Render<MetricCard>(p => p
            .Add(x => x.Title, "Open tasks")
            .Add(x => x.Value, "1,284")
            .Add(x => x.Description, "12 due today"));

        Assert.Equal("1,284", cut.Find(".metric").TextContent);
        Assert.Contains("Open tasks", cut.Markup);
        Assert.Contains("12 due today", cut.Markup);
    }

    [Fact]
    public void BarChartCard_scales_bars_to_the_peak_and_summarises_values()
    {
        var cut = Render<BarChartCard>(p => p
            .Add(x => x.Title, "Weekly")
            .Add(x => x.Points, [new ChartPoint("Mon", 2), new ChartPoint("Tue", 4), new ChartPoint("Wed", 0)]));

        Assert.Equal("Weekly: Mon: 2, Tue: 4, Wed: 0", cut.Find(".chart").GetAttribute("aria-label"));
        Assert.Equal("img", cut.Find(".chart").GetAttribute("role"));
        Assert.Equal(["height:50%", "height:100%", "height:0%"], cut.FindAll(".bar").Select(b => b.GetAttribute("style")));
        var peak = Assert.Single(cut.FindAll(".bar-column.peak"));
        Assert.Contains("Tue", peak.TextContent);
    }

    [Fact]
    public void BarChartCard_handles_empty_and_all_zero_data()
    {
        var empty = Render<BarChartCard>();
        var zeros = Render<BarChartCard>(p => p.Add(x => x.Points, [new ChartPoint("Mon", 0), new ChartPoint("Tue", 0)]));

        Assert.Empty(empty.FindAll(".bar"));
        Assert.Equal("Activity: ", empty.Find(".chart").GetAttribute("aria-label"));
        Assert.Empty(zeros.FindAll(".bar-column.peak"));
        Assert.All(zeros.FindAll(".bar"), b => Assert.Equal("height:0%", b.GetAttribute("style")));
    }

    [Fact]
    public void ProgressCard_clamps_percentages_and_labels_progress_bars()
    {
        var cut = Render<ProgressCard>(p => p
            .Add(x => x.Title, "Projects")
            .Add(x => x.Items, [new ProgressItem("Launch", 150), new ProgressItem("Research", -10), new ProgressItem("Docs", 42)]));

        Assert.Equal(["100%", "0%", "42%"], cut.FindAll(".project-row .section-heading .muted").Select(e => e.TextContent));
        Assert.Contains("aria-label=\"Launch\"", cut.Markup);
    }

    [Fact]
    public void PageHeader_and_GlassCard_render_their_content()
    {
        var header = Render<PageHeader>(p => p
            .Add(x => x.Eyebrow, "Workspace")
            .Add(x => x.Title, "Overview")
            .Add(x => x.Actions, "<button id=\"action\">Add</button>"));
        var card = Render<GlassCard>(p => p.Add(x => x.Title, "Section").Add(x => x.Class, "wide").AddChildContent("<p>Body</p>"));
        var untitled = Render<GlassCard>(p => p.AddChildContent("<p>Body</p>"));

        Assert.Equal("Overview", header.Find("h1").TextContent);
        Assert.Equal("Workspace", header.Find(".eyebrow").TextContent);
        Assert.NotNull(header.Find(".page-heading #action"));
        Assert.Equal("Section", card.Find("h2").TextContent);
        Assert.Equal("Body", card.Find("p").TextContent);
        Assert.Contains("wide", card.Markup);
        Assert.Empty(untitled.FindAll(".section-heading"));
    }
}
