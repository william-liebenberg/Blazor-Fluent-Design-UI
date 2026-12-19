using System.Globalization;
using System.Text;

namespace FluentWorkspace.UI;

/// <summary>Builds CSS custom property declarations for a theme. Only validated hex colours and clamped integers are emitted.</summary>
internal static class WorkspaceThemeCss
{
    public static string Declarations(WorkspaceTheme theme, bool dark)
    {
        var css = new StringBuilder();
        void Add(string name, string? value) { if (value is not null) css.Append(name).Append(':').Append(value).Append(';'); }

        Add("--fw-radius", Px(theme.Radius, WorkspaceThemeValidator.MaxRadius));
        Add("--fw-blur", Px(theme.Blur, WorkspaceThemeValidator.MaxBlur));
        var p = theme.PaletteFor(dark);
        if (p is null) return css.ToString();

        Add("--fw-background", WorkspaceThemeColor.Normalize(p.Background));
        Add("--fw-surface", WorkspaceThemeColor.WithOpacity(p.Surface, p.SurfaceOpacity));
        Add("--fw-surface-solid", WorkspaceThemeColor.Composite(p.Surface, p.SurfaceOpacity, p.Background));
        Add("--fw-ink", WorkspaceThemeColor.Normalize(p.Ink));
        Add("--fw-muted", WorkspaceThemeColor.Normalize(p.Muted));
        Add("--fw-accent", WorkspaceThemeColor.Normalize(p.Accent));
        Add("--fw-accent-2", WorkspaceThemeColor.Normalize(p.Accent2));
        Add("--fw-glow-1", WorkspaceThemeColor.WithOpacity(p.Glow1, p.GlowOpacity));
        Add("--fw-glow-2", WorkspaceThemeColor.WithOpacity(p.Glow2, p.GlowOpacity));
        Add("--fw-glow-3", WorkspaceThemeColor.WithOpacity(p.Glow3, p.GlowOpacity));
        Add("--fw-glow-4", WorkspaceThemeColor.WithOpacity(p.Glow4, p.GlowOpacity));

        var brand = WorkspaceThemeColor.Normalize(p.Brand);
        var accent = WorkspaceThemeColor.Normalize(p.Accent);
        if (brand is null || accent is null) return css.ToString();

        // Fluent UI brand tokens for native controls, derived from the brand (fills) and accent (dark-mode foregrounds).
        const string black = "#000000", white = "#ffffff";
        var hover = dark ? WorkspaceThemeColor.Mix(brand, white, .08) : WorkspaceThemeColor.Mix(brand, black, .10);
        var pressed = WorkspaceThemeColor.Mix(brand, black, dark ? .12 : .22);
        Add("--colorBrandBackground", brand);
        Add("--colorBrandBackgroundHover", hover);
        Add("--colorBrandBackgroundPressed", pressed);
        Add("--colorBrandBackground2", dark ? WorkspaceThemeColor.Mix(brand, p.Background, .78) : WorkspaceThemeColor.Mix(brand, white, .9));
        Add("--colorBrandStroke1", dark ? accent : brand);
        Add("--colorBrandStroke2", dark ? WorkspaceThemeColor.Mix(brand, black, .4) : WorkspaceThemeColor.Mix(brand, white, .65));
        var foreground = dark ? accent : WorkspaceThemeColor.Mix(brand, black, .10);
        Add("--colorBrandForeground1", foreground);
        Add("--colorBrandForegroundLink", foreground);
        Add("--colorBrandForegroundLinkHover", dark ? WorkspaceThemeColor.Mix(accent, white, .2) : WorkspaceThemeColor.Mix(brand, black, .22));
        Add("--colorBrandForegroundLinkPressed", dark ? WorkspaceThemeColor.Mix(accent, black, .1) : WorkspaceThemeColor.Mix(brand, black, .32));
        var compound = dark ? accent : brand;
        Add("--colorCompoundBrandBackground", compound);
        Add("--colorCompoundBrandBackgroundHover", dark ? WorkspaceThemeColor.Mix(accent, white, .12) : hover);
        Add("--colorCompoundBrandBackgroundPressed", dark ? WorkspaceThemeColor.Mix(accent, black, .1) : pressed);
        Add("--colorCompoundBrandStroke", compound);
        return css.ToString();
    }

    /// <summary>
    /// Declarations for the document root, which owns the page scrollbar: the colour scheme and a scrollbar thumb tinted from the accent
    /// (the same mix as the in-workspace scrollbars in workspace.css) over the theme background.
    /// </summary>
    public static string RootDeclarations(WorkspaceTheme theme, bool dark)
    {
        var css = dark ? "color-scheme:dark;" : "color-scheme:light;";
        var p = theme.PaletteFor(dark);
        var thumb = WorkspaceThemeColor.Mix(p?.Accent, p?.Muted, .4);
        var track = WorkspaceThemeColor.Normalize(p?.Background);
        return thumb is null || track is null ? css : $"{css}scrollbar-color:{thumb} {track};";
    }

    private static string Px(int value, int max) => Math.Clamp(value, 0, max).ToString(CultureInfo.InvariantCulture) + "px";
}
