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
        Assert.Equal(["aurora", "ocean", "ember", "daylight", "midnight", "nordic", "sandstone", "paper", "graphite", "linen", "synthwave", "circuit", "volt"], WorkspaceThemes.All.Select(t => t.Id));
        Assert.All(WorkspaceThemes.All, t => Assert.True(t.IsReadOnly));
        Assert.Equal(WorkspaceThemeModes.Light, WorkspaceThemes.Daylight.Modes);
        Assert.Equal(WorkspaceThemeModes.Dark, WorkspaceThemes.Midnight.Modes);
        Assert.Equal(WorkspaceThemeModes.Light, WorkspaceThemes.Linen.Modes);
        Assert.Equal(WorkspaceThemeModes.Dark, WorkspaceThemes.Circuit.Modes);
        Assert.All([WorkspaceThemes.Nordic, WorkspaceThemes.Sandstone], t => Assert.Equal(WorkspaceThemeStyle.Solid, t.Style));
        Assert.All([WorkspaceThemes.Paper, WorkspaceThemes.Graphite, WorkspaceThemes.Linen], t => Assert.Equal(WorkspaceThemeStyle.Flat, t.Style));
        Assert.All([WorkspaceThemes.Synthwave, WorkspaceThemes.Circuit, WorkspaceThemes.Volt], t => Assert.Equal(WorkspaceThemeStyle.Neon, t.Style));
        Assert.All([WorkspaceThemes.Aurora, WorkspaceThemes.Ocean, WorkspaceThemes.Ember, WorkspaceThemes.Daylight, WorkspaceThemes.Midnight], t => Assert.Equal(WorkspaceThemeStyle.Glass, t.Style));
    }

    [Fact]
    public void Non_glass_presets_use_opaque_cards_without_blur()
    {
        Assert.All(WorkspaceThemes.All.Where(t => t.Style != WorkspaceThemeStyle.Glass), t =>
        {
            Assert.Equal(0, t.Blur);
            Assert.All(new[] { t.Light, t.Dark }.OfType<WorkspaceThemePalette>(), p => Assert.True(p.SurfaceOpacity >= 90, $"{t.Id} surface opacity {p.SurfaceOpacity}"));
        });
        Assert.All(WorkspaceThemes.All.Where(t => t.Style == WorkspaceThemeStyle.Flat).SelectMany(t => new[] { t.Light, t.Dark }.OfType<WorkspaceThemePalette>()),
            p => Assert.Equal(0, p.GlowOpacity));
    }

    [Fact]
    public void Style_defaults_to_glass()
    {
        var theme = new WorkspaceTheme { Id = "t", Name = "T" };

        Assert.Equal(WorkspaceThemeStyle.Glass, theme.Style);
        Assert.True(theme.Glass);
    }

    [Theory]
    [InlineData(WorkspaceThemeStyle.Glass, true)]
    [InlineData(WorkspaceThemeStyle.Solid, false)]
    [InlineData(WorkspaceThemeStyle.Flat, false)]
    [InlineData(WorkspaceThemeStyle.Neon, false)]
    public void Glass_is_true_only_for_the_glass_style(WorkspaceThemeStyle style, bool glass) =>
        Assert.Equal(glass, (WorkspaceThemes.Aurora with { Style = style }).Glass);

    [Theory]
    [InlineData(WorkspaceThemeStyle.Glass, false, WorkspaceThemeStyle.Solid)]
    [InlineData(WorkspaceThemeStyle.Solid, false, WorkspaceThemeStyle.Solid)]
    [InlineData(WorkspaceThemeStyle.Flat, false, WorkspaceThemeStyle.Flat)]
    [InlineData(WorkspaceThemeStyle.Neon, false, WorkspaceThemeStyle.Neon)]
    [InlineData(WorkspaceThemeStyle.Solid, true, WorkspaceThemeStyle.Glass)]
    [InlineData(WorkspaceThemeStyle.Neon, true, WorkspaceThemeStyle.Glass)]
    public void Setting_Glass_maps_onto_Style(WorkspaceThemeStyle style, bool glass, WorkspaceThemeStyle expected) =>
        Assert.Equal(expected, (WorkspaceThemes.Aurora with { Style = style } with { Glass = glass }).Style);
}
