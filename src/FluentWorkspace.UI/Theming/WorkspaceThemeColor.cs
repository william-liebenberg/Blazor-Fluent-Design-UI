using System.Globalization;
using System.Text.RegularExpressions;

namespace FluentWorkspace.UI;

/// <summary>Hex colour helpers and WCAG contrast calculations used by themes and the theme editor.</summary>
public static partial class WorkspaceThemeColor
{
    [GeneratedRegex("^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$")]
    private static partial Regex HexPattern();

    /// <summary>True for <c>#rgb</c> or <c>#rrggbb</c>.</summary>
    public static bool IsValid(string? value) => value is not null && HexPattern().IsMatch(value);

    /// <summary>Normalises <c>#rgb</c>/<c>#RRGGBB</c> to lowercase <c>#rrggbb</c>; returns <c>null</c> when invalid.</summary>
    public static string? Normalize(string? value)
    {
        value = value?.Trim();
        if (!IsValid(value)) return null;
        var hex = value![1..].ToLowerInvariant();
        if (hex.Length == 3) hex = string.Concat(hex.Select(c => new string(c, 2)));
        return "#" + hex;
    }

    /// <summary>Appends an alpha channel for an opacity percentage, producing <c>#rrggbbaa</c> (or <c>#rrggbb</c> at 100%).</summary>
    public static string? WithOpacity(string? color, int opacity)
    {
        var hex = Normalize(color);
        if (hex is null) return null;
        // Integer maths avoids floating-point drift (50% must be 0x80, not 0x7f).
        var alpha = (Math.Clamp(opacity, 0, 100) * 255 + 50) / 100;
        return alpha >= 255 ? hex : hex + alpha.ToString("x2", CultureInfo.InvariantCulture);
    }

    /// <summary>Linear sRGB interpolation from <paramref name="color"/> towards <paramref name="target"/> by <paramref name="amount"/> (0–1).</summary>
    public static string? Mix(string? color, string? target, double amount)
    {
        if (!TryRgb(color, out var a) || !TryRgb(target, out var b)) return null;
        amount = Math.Clamp(amount, 0, 1);
        return ToHex(a.R + (b.R - a.R) * amount, a.G + (b.G - a.G) * amount, a.B + (b.B - a.B) * amount);
    }

    /// <summary>The colour seen when <paramref name="color"/> at <paramref name="opacity"/>% is drawn over <paramref name="backdrop"/>.</summary>
    public static string? Composite(string? color, int opacity, string? backdrop) => Mix(backdrop, color, Math.Clamp(opacity, 0, 100) / 100d);

    /// <summary>WCAG 2.x contrast ratio (1–21), or 0 when either colour is invalid.</summary>
    public static double Contrast(string? foreground, string? background)
    {
        if (!TryRgb(foreground, out var f) || !TryRgb(background, out var b)) return 0;
        var l1 = Luminance(f);
        var l2 = Luminance(b);
        return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
    }

    private static double Luminance((double R, double G, double B) c)
    {
        static double Channel(double v) { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    private static bool TryRgb(string? value, out (double R, double G, double B) rgb)
    {
        var hex = Normalize(value);
        if (hex is null) { rgb = default; return false; }
        rgb = (Convert.ToInt32(hex[1..3], 16), Convert.ToInt32(hex[3..5], 16), Convert.ToInt32(hex[5..7], 16));
        return true;
    }

    private static string ToHex(double r, double g, double b) =>
        string.Create(CultureInfo.InvariantCulture, $"#{(int)Math.Round(r):x2}{(int)Math.Round(g):x2}{(int)Math.Round(b):x2}");
}
