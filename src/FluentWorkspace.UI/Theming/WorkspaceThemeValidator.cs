using System.Text.RegularExpressions;

namespace FluentWorkspace.UI;

/// <summary>One WCAG contrast measurement for a theme palette.</summary>
public sealed record WorkspaceThemeContrastCheck(string Label, double Ratio, double Minimum)
{
    public bool Passes => Ratio >= Minimum;
}

/// <summary>Validation, normalisation and contrast checks for <see cref="WorkspaceTheme"/>.</summary>
public static partial class WorkspaceThemeValidator
{
    public const int MaxNameLength = 40;
    public const int MaxRadius = 32;
    public const int MaxBlur = 48;

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,63}$")]
    private static partial Regex IdPattern();

    public static bool IsValidId(string? id) => id is not null && IdPattern().IsMatch(id);

    /// <summary>Returns user-facing validation errors; empty when the theme is valid.</summary>
    public static IReadOnlyList<string> Validate(WorkspaceTheme? theme)
    {
        if (theme is null) return ["Theme is required."];
        var errors = new List<string>();
        if (!IsValidId(theme.Id)) errors.Add("Theme id must use lowercase letters, digits and hyphens.");
        var name = theme.Name?.Trim() ?? "";
        if (name.Length == 0) errors.Add("Enter a theme name.");
        else if (name.Length > MaxNameLength) errors.Add($"Theme name must be {MaxNameLength} characters or fewer.");
        if ((theme.Modes & WorkspaceThemeModes.Both) == 0 || (theme.Modes & ~WorkspaceThemeModes.Both) != 0) errors.Add("Choose light mode, dark mode or both.");
        if (theme.Radius is < 0 or > MaxRadius) errors.Add($"Corner radius must be between 0 and {MaxRadius}px.");
        if (theme.Blur is < 0 or > MaxBlur) errors.Add($"Glass blur must be between 0 and {MaxBlur}px.");
        if (!Enum.IsDefined(theme.Style)) errors.Add("Choose glass, solid, flat or neon surfaces.");
        if (theme.SupportsLight) ValidatePalette(theme.Light, "Light", errors);
        if (theme.SupportsDark) ValidatePalette(theme.Dark, "Dark", errors);
        return errors;
    }

    private static void ValidatePalette(WorkspaceThemePalette? palette, string mode, List<string> errors)
    {
        if (palette is null) { errors.Add($"{mode} palette is required for a theme that supports {mode.ToLowerInvariant()} mode."); return; }
        foreach (var (label, value) in Colors(palette))
            if (!WorkspaceThemeColor.IsValid(value)) errors.Add($"{mode} {label} must be a hex colour such as #6d5dfc.");
        if (palette.Brand is not null && !WorkspaceThemeColor.IsValid(palette.Brand)) errors.Add($"{mode} brand must be a hex colour or empty.");
        if (palette.SurfaceOpacity is < 0 or > 100) errors.Add($"{mode} surface opacity must be between 0 and 100%.");
        if (palette.GlowOpacity is < 0 or > 100) errors.Add($"{mode} glow opacity must be between 0 and 100%.");
    }

    private static IEnumerable<(string Label, string Value)> Colors(WorkspaceThemePalette p) =>
    [
        ("background", p.Background), ("surface", p.Surface), ("text", p.Ink), ("muted text", p.Muted),
        ("accent", p.Accent), ("secondary accent", p.Accent2), ("glow 1", p.Glow1), ("glow 2", p.Glow2), ("glow 3", p.Glow3), ("glow 4", p.Glow4),
    ];

    /// <summary>Trims the name, lowercases and expands colours, and drops palettes for unsupported modes. Invalid values are left for <see cref="Validate"/> to report.</summary>
    public static WorkspaceTheme Normalize(WorkspaceTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme with
        {
            Name = theme.Name?.Trim() ?? "",
            Light = theme.SupportsLight ? NormalizePalette(theme.Light) : null,
            Dark = theme.SupportsDark ? NormalizePalette(theme.Dark) : null,
        };
    }

    private static WorkspaceThemePalette? NormalizePalette(WorkspaceThemePalette? p)
    {
        if (p is null) return null;
        static string N(string v) => WorkspaceThemeColor.Normalize(v) ?? v;
        return p with
        {
            Background = N(p.Background), Surface = N(p.Surface), Ink = N(p.Ink), Muted = N(p.Muted), Accent = N(p.Accent), Accent2 = N(p.Accent2),
            Brand = string.IsNullOrWhiteSpace(p.Brand) ? null : N(p.Brand),
            Glow1 = N(p.Glow1), Glow2 = N(p.Glow2), Glow3 = N(p.Glow3), Glow4 = N(p.Glow4),
        };
    }

    /// <summary>
    /// Approximate WCAG checks for a palette. Text is measured against the card surface composited over the background (the solid card colour
    /// for non-glass styles); ambient glows are not included, so keep a margin above the minimum.
    /// </summary>
    public static IReadOnlyList<WorkspaceThemeContrastCheck> CheckContrast(WorkspaceThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var card = WorkspaceThemeColor.Composite(palette.Surface, palette.SurfaceOpacity, palette.Background);
        var checks = new List<WorkspaceThemeContrastCheck>
        {
            new("Text on cards", WorkspaceThemeColor.Contrast(palette.Ink, card), 4.5),
            new("Muted text on cards", WorkspaceThemeColor.Contrast(palette.Muted, card), 4.5),
            new("Accent on cards (large text, graphics)", WorkspaceThemeColor.Contrast(palette.Accent, card), 3),
        };
        if (palette.Brand is not null) checks.Add(new("White text on brand buttons", WorkspaceThemeColor.Contrast("#ffffff", palette.Brand), 4.5));
        return checks;
    }
}
