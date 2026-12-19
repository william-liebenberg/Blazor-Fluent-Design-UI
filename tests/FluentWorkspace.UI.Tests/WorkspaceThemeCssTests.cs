using FluentWorkspace.UI.Testing;

namespace FluentWorkspace.UI.Tests;

public class WorkspaceThemeCssTests
{
    [Fact]
    public void Declarations_emit_workspace_tokens_for_the_requested_mode()
    {
        var theme = WorkspaceThemes.Aurora;
        var light = theme.Light!;

        var css = WorkspaceThemeCss.Declarations(theme, dark: false);

        Assert.Contains($"--fw-radius:{theme.Radius}px;", css);
        Assert.Contains($"--fw-blur:{theme.Blur}px;", css);
        Assert.Contains($"--fw-background:{light.Background};", css);
        Assert.Contains($"--fw-surface:{WorkspaceThemeColor.WithOpacity(light.Surface, light.SurfaceOpacity)};", css);
        Assert.Contains($"--fw-surface-solid:{WorkspaceThemeColor.Composite(light.Surface, light.SurfaceOpacity, light.Background)};", css);
        Assert.Contains($"--fw-ink:{light.Ink};", css);
        Assert.Contains($"--fw-muted:{light.Muted};", css);
        Assert.Contains($"--fw-accent:{light.Accent};", css);
        Assert.Contains($"--fw-accent-2:{light.Accent2};", css);
        Assert.Contains($"--fw-glow-4:{WorkspaceThemeColor.WithOpacity(light.Glow4, light.GlowOpacity)};", css);
        Assert.DoesNotContain(theme.Dark!.Background, css);
    }

    [Fact]
    public void Declarations_clamp_radius_and_blur()
    {
        var css = WorkspaceThemeCss.Declarations(WorkspaceThemes.Aurora with { Radius = 500, Blur = -5 }, dark: false);

        Assert.Contains("--fw-radius:32px;", css);
        Assert.Contains("--fw-blur:0px;", css);
    }

    [Fact]
    public void Declarations_emit_only_shape_tokens_when_mode_has_no_palette()
    {
        var css = WorkspaceThemeCss.Declarations(WorkspaceThemes.Daylight, dark: true);

        Assert.Equal($"--fw-radius:{WorkspaceThemes.Daylight.Radius}px;--fw-blur:{WorkspaceThemes.Daylight.Blur}px;", css);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Declarations_derive_fluent_brand_tokens_only_when_brand_is_set(bool dark)
    {
        var theme = InMemoryWorkspaceThemeStore.CustomTheme();
        var palette = theme.PaletteFor(dark)!;

        var branded = WorkspaceThemeCss.Declarations(theme, dark);
        var unbranded = WorkspaceThemeCss.Declarations(theme with { Light = theme.Light! with { Brand = null }, Dark = theme.Dark! with { Brand = null } }, dark);

        Assert.Contains($"--colorBrandBackground:{palette.Brand};", branded);
        Assert.Contains("--colorCompoundBrandStroke:", branded);
        Assert.DoesNotContain("--colorBrand", unbranded);
        Assert.DoesNotContain("--colorCompoundBrand", unbranded);
    }

    [Fact]
    public void Declarations_omit_invalid_values_so_input_cannot_escape_the_rule()
    {
        var theme = InMemoryWorkspaceThemeStore.CustomTheme();
        theme = theme with { Light = theme.Light! with { Accent = "red;}body{display:none", Ink = "</style><script>" } };

        var css = WorkspaceThemeCss.Declarations(theme, dark: false);

        Assert.DoesNotContain("--fw-accent:", css);
        Assert.DoesNotContain("--fw-ink:", css);
        Assert.DoesNotContain("--colorBrand", css);
        Assert.DoesNotContain("}", css);
        Assert.DoesNotContain("<", css);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Root_declarations_set_the_colour_scheme_and_an_accent_tinted_page_scrollbar(bool dark)
    {
        var palette = WorkspaceThemes.Aurora.PaletteFor(dark)!;

        var css = WorkspaceThemeCss.RootDeclarations(WorkspaceThemes.Aurora, dark);

        Assert.Equal($"color-scheme:{(dark ? "dark" : "light")};scrollbar-color:{WorkspaceThemeColor.Mix(palette.Accent, palette.Muted, .4)} {WorkspaceThemeColor.Normalize(palette.Background)};", css);
    }

    [Fact]
    public void Root_declarations_keep_only_the_colour_scheme_without_a_valid_palette()
    {
        var invalid = WorkspaceThemes.Aurora with { Light = WorkspaceThemes.Aurora.Light! with { Accent = "red;}html{display:none" } };

        Assert.Equal("color-scheme:dark;", WorkspaceThemeCss.RootDeclarations(WorkspaceThemes.Daylight, dark: true));
        Assert.Equal("color-scheme:light;", WorkspaceThemeCss.RootDeclarations(invalid, dark: false));
    }

    public static TheoryData<string, bool> PresetModes =>
        [.. WorkspaceThemes.All.SelectMany(t => new[] { (t.Id, false), (t.Id, true) })];

    [Theory]
    [MemberData(nameof(PresetModes))]
    public void Declarations_contain_no_characters_needing_html_or_css_escaping(string id, bool dark)
    {
        var css = WorkspaceThemeCss.Declarations(WorkspaceThemes.All.Single(t => t.Id == id), dark)
            + WorkspaceThemeCss.RootDeclarations(WorkspaceThemes.All.Single(t => t.Id == id), dark);

        Assert.DoesNotMatch("[\"'<>&{}\\\\]", css);
    }
}
