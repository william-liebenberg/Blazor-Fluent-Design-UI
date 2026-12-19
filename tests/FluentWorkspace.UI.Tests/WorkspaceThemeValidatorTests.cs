using FluentWorkspace.UI.Testing;

namespace FluentWorkspace.UI.Tests;

public class WorkspaceThemeValidatorTests
{
    private static WorkspaceTheme Valid => InMemoryWorkspaceThemeStore.CustomTheme();

    public static TheoryData<string> PresetIds => [.. WorkspaceThemes.All.Select(t => t.Id)];

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Presets_are_valid(string id) =>
        Assert.Empty(WorkspaceThemeValidator.Validate(WorkspaceThemes.All.Single(t => t.Id == id)));

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Presets_pass_their_contrast_checks(string id)
    {
        var theme = WorkspaceThemes.All.Single(t => t.Id == id);
        var palettes = new[] { theme.SupportsLight ? theme.Light : null, theme.SupportsDark ? theme.Dark : null }.OfType<WorkspaceThemePalette>();

        Assert.All(palettes.SelectMany(WorkspaceThemeValidator.CheckContrast), check => Assert.True(check.Passes, $"{id}: {check.Label} is {check.Ratio:0.00}, needs {check.Minimum}"));
    }

    [Theory]
    [InlineData("aurora", true)]
    [InlineData("custom-1a2b", true)]
    [InlineData("Aurora", false)]
    [InlineData("-leading-hyphen", false)]
    [InlineData("has space", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidId_requires_lowercase_slug(string? id, bool expected) =>
        Assert.Equal(expected, WorkspaceThemeValidator.IsValidId(id));

    [Fact]
    public void IsValidId_rejects_ids_longer_than_64_characters() =>
        Assert.False(WorkspaceThemeValidator.IsValidId(new string('a', 65)));

    [Fact]
    public void Validate_requires_a_theme() =>
        Assert.Equal(["Theme is required."], WorkspaceThemeValidator.Validate(null));

    [Theory]
    [InlineData("   ", "Enter a theme name.")]
    [InlineData("12345678901234567890123456789012345678901", "Theme name must be 40 characters or fewer.")]
    public void Validate_reports_name_problems(string name, string error) =>
        Assert.Contains(error, WorkspaceThemeValidator.Validate(Valid with { Name = name }));

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Validate_rejects_unknown_modes(int modes) =>
        Assert.Contains("Choose light mode, dark mode or both.", WorkspaceThemeValidator.Validate(Valid with { Modes = (WorkspaceThemeModes)modes }));

    [Fact]
    public void Validate_rejects_unknown_styles()
    {
        Assert.Contains("Choose glass, solid, flat or neon surfaces.", WorkspaceThemeValidator.Validate(Valid with { Style = (WorkspaceThemeStyle)9 }));
        Assert.All(Enum.GetValues<WorkspaceThemeStyle>(), s => Assert.Empty(WorkspaceThemeValidator.Validate(Valid with { Style = s })));
    }

    [Fact]
    public void Validate_reports_out_of_range_shape_values()
    {
        var errors = WorkspaceThemeValidator.Validate(Valid with { Radius = 33, Blur = -1 });

        Assert.Contains("Corner radius must be between 0 and 32px.", errors);
        Assert.Contains("Glass blur must be between 0 and 48px.", errors);
    }

    [Fact]
    public void Validate_requires_palettes_for_supported_modes_only()
    {
        Assert.Contains("Light palette is required for a theme that supports light mode.", WorkspaceThemeValidator.Validate(Valid with { Light = null }));
        Assert.Empty(WorkspaceThemeValidator.Validate(Valid with { Modes = WorkspaceThemeModes.Dark, Light = null }));
        Assert.Empty(WorkspaceThemeValidator.Validate(Valid with { Modes = WorkspaceThemeModes.Light, Dark = Valid.Dark! with { Accent = "invalid" } }));
    }

    [Fact]
    public void Validate_reports_invalid_palette_values()
    {
        var palette = Valid.Light! with { Accent = "blue", Brand = "nope", SurfaceOpacity = 101, GlowOpacity = -1 };

        var errors = WorkspaceThemeValidator.Validate(Valid with { Light = palette });

        Assert.Contains("Light accent must be a hex colour such as #6d5dfc.", errors);
        Assert.Contains("Light brand must be a hex colour or empty.", errors);
        Assert.Contains("Light surface opacity must be between 0 and 100%.", errors);
        Assert.Contains("Light glow opacity must be between 0 and 100%.", errors);
    }

    [Fact]
    public void Normalize_trims_name_expands_colours_and_drops_unsupported_palettes()
    {
        var theme = Valid with
        {
            Name = "  Spaced  ",
            Modes = WorkspaceThemeModes.Light,
            Light = Valid.Light! with { Accent = "#ABC", Brand = "  " },
        };

        var normalized = WorkspaceThemeValidator.Normalize(theme);

        Assert.Equal("Spaced", normalized.Name);
        Assert.Equal("#aabbcc", normalized.Light!.Accent);
        Assert.Null(normalized.Light.Brand);
        Assert.Null(normalized.Dark);
    }

    [Fact]
    public void Normalize_leaves_invalid_values_for_validation_to_report()
    {
        var normalized = WorkspaceThemeValidator.Normalize(Valid with { Light = Valid.Light! with { Ink = "ink" } });

        Assert.Equal("ink", normalized.Light!.Ink);
    }

    [Fact]
    public void CheckContrast_adds_brand_check_only_when_brand_is_set()
    {
        var palette = Valid.Light!;

        Assert.Equal(4, WorkspaceThemeValidator.CheckContrast(palette).Count);
        var withoutBrand = WorkspaceThemeValidator.CheckContrast(palette with { Brand = null });
        Assert.Equal(["Text on cards", "Muted text on cards", "Accent on cards (large text, graphics)"], withoutBrand.Select(c => c.Label));
    }

    [Fact]
    public void CheckContrast_measures_text_against_composited_card()
    {
        var palette = Valid.Light! with { Background = "#000000", Surface = "#ffffff", SurfaceOpacity = 100, Ink = "#000000" };

        var text = WorkspaceThemeValidator.CheckContrast(palette).Single(c => c.Label == "Text on cards");

        Assert.Equal(21, text.Ratio, 2);
        Assert.True(text.Passes);
    }

    [Fact]
    public void CheckContrast_flags_low_contrast()
    {
        var palette = Valid.Light! with { Background = "#ffffff", Surface = "#ffffff", Muted = "#eeeeee" };

        var muted = WorkspaceThemeValidator.CheckContrast(palette).Single(c => c.Label == "Muted text on cards");

        Assert.False(muted.Passes);
        Assert.Equal(4.5, muted.Minimum);
    }
}
