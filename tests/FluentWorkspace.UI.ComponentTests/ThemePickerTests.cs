using FluentWorkspace.UI.Components;
using Microsoft.FluentUI.AspNetCore.Components;

namespace FluentWorkspace.UI.ComponentTests;

public class ThemePickerTests : WorkspaceTestContext
{
    private IRenderedComponent<FluentSelect<WorkspaceTheme, string>> Select(IRenderedComponent<ThemePicker> cut) =>
        cut.FindComponent<FluentSelect<WorkspaceTheme, string>>();

    [Theory]
    [InlineData("aurora", "Aurora")]
    [InlineData("daylight", "Daylight (light only)")]
    [InlineData("midnight", "Midnight (dark only)")]
    [InlineData("linen", "Linen (light only)")]
    [InlineData("circuit", "Circuit (dark only)")]
    public void ThemeLabel_names_single_mode_themes(string id, string expected) =>
        Assert.Equal(expected, ThemePicker.ThemeLabel(WorkspaceThemes.All.Single(t => t.Id == id)));

    [Fact]
    public void Lists_every_theme_and_selects_the_saved_theme_after_loading()
    {
        Store.Data = new([], "ember");

        var cut = Render<ThemePicker>();

        cut.WaitForAssertion(() => Assert.Equal("ember", Select(cut).Instance.Value));
        Assert.Equal(1, Store.LoadCount);
        foreach (var label in WorkspaceThemes.All.Select(ThemePicker.ThemeLabel)) Assert.Contains(label, cut.Markup);
    }

    [Fact]
    public void Is_disabled_until_themes_are_loaded()
    {
        Store.LoadGate = new();

        var cut = Render<ThemePicker>();

        Assert.True(Select(cut).Instance.Disabled);
        Store.LoadGate.SetResult();
        cut.WaitForAssertion(() => Assert.False(Select(cut).Instance.Disabled));
    }

    [Fact]
    public async Task Selecting_a_theme_applies_saves_and_raises_OnThemeChanged()
    {
        WorkspaceTheme? changed = null;
        var cut = Render<ThemePicker>(p => p.Add(x => x.OnThemeChanged, t => changed = t));

        await cut.InvokeAsync(() => Select(cut).Instance.ValueChanged.InvokeAsync("ocean"));

        Assert.Equal("ocean", Themes.ActiveTheme.Id);
        Assert.Equal("ocean", Store.Data!.ActiveThemeId);
        Assert.Equal("ocean", changed?.Id);
    }

    [Fact]
    public async Task Reports_when_the_choice_cannot_be_saved()
    {
        var raised = false;
        var cut = Render<ThemePicker>(p => p.Add(x => x.OnThemeChanged, () => raised = true));
        Store.SaveException = new IOException("quota");

        await cut.InvokeAsync(() => Select(cut).Instance.ValueChanged.InvokeAsync("ocean"));

        Assert.Equal("Theme applied, but it could not be saved for next time.", cut.Find("[role=status]").TextContent);
        Assert.Equal("ocean", Themes.ActiveTheme.Id);
        Assert.False(raised);
    }

    [Fact]
    public async Task Follows_theme_changes_made_elsewhere()
    {
        var cut = Render<ThemePicker>();
        cut.WaitForAssertion(() => Assert.False(Select(cut).Instance.Disabled));

        await cut.InvokeAsync(() => Themes.SetActiveThemeAsync("midnight"));

        cut.WaitForAssertion(() => Assert.Equal("midnight", Select(cut).Instance.Value));
    }

    [Fact]
    public void Uses_visible_label_when_provided_and_accessible_name_otherwise()
    {
        var labelled = Render<ThemePicker>(p => p.Add(x => x.Label, "Workspace theme"));
        var unlabelled = Render<ThemePicker>();

        Assert.Equal("Workspace theme", Select(labelled).Instance.Label);
        Assert.Null(Select(unlabelled).Instance.Label);
        Assert.Contains("aria-label=\"Theme\"", unlabelled.Markup);
    }
}
