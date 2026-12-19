namespace FluentWorkspace.UI.Tests;

public class WorkspaceThemeTests
{
    [Theory]
    [InlineData(WorkspaceThemeModes.Both, false, false)]
    [InlineData(WorkspaceThemeModes.Both, true, true)]
    [InlineData(WorkspaceThemeModes.Light, true, false)]
    [InlineData(WorkspaceThemeModes.Light, false, false)]
    [InlineData(WorkspaceThemeModes.Dark, false, true)]
    [InlineData(WorkspaceThemeModes.Dark, true, true)]
    public void ResolveDark_uses_preference_only_when_both_modes_are_supported(WorkspaceThemeModes modes, bool preferDark, bool expected)
    {
        var theme = WorkspaceThemes.Aurora with { Modes = modes };

        Assert.Equal(expected, theme.ResolveDark(preferDark));
    }

    [Theory]
    [InlineData(WorkspaceThemeModes.Light, true, false, false)]
    [InlineData(WorkspaceThemeModes.Dark, false, true, false)]
    [InlineData(WorkspaceThemeModes.Both, true, true, true)]
    public void Support_flags_follow_modes(WorkspaceThemeModes modes, bool light, bool dark, bool both)
    {
        var theme = WorkspaceThemes.Aurora with { Modes = modes };

        Assert.Equal(light, theme.SupportsLight);
        Assert.Equal(dark, theme.SupportsDark);
        Assert.Equal(both, theme.SupportsBoth);
    }

    [Fact]
    public void PaletteFor_returns_the_palette_for_the_mode()
    {
        var theme = WorkspaceThemes.Aurora;

        Assert.Same(theme.Light, theme.PaletteFor(dark: false));
        Assert.Same(theme.Dark, theme.PaletteFor(dark: true));
    }

    [Fact]
    public void Presets_have_unique_ids_and_are_read_only()
    {
        Assert.Equal(["aurora", "ocean", "ember", "daylight", "midnight"], WorkspaceThemes.All.Select(t => t.Id));
        Assert.All(WorkspaceThemes.All, t => Assert.True(t.IsReadOnly));
        Assert.Equal(WorkspaceThemeModes.Light, WorkspaceThemes.Daylight.Modes);
        Assert.Equal(WorkspaceThemeModes.Dark, WorkspaceThemes.Midnight.Modes);
    }
}
