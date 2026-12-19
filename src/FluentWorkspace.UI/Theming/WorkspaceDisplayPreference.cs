namespace FluentWorkspace.UI;

/// <summary>
/// The shell's display state, mirrored into a cookie as "preferDark.dark.themeId" (for example "1.1.aurora") so the first render (server
/// prerendering or WebAssembly) paints the saved mode and theme instead of flashing the defaults. The value is user-controlled: parse strictly.
/// </summary>
internal readonly record struct WorkspaceDisplayPreference(bool PrefersDark, bool Dark, string ThemeId)
{
    public override string ToString() => $"{(PrefersDark ? 1 : 0)}.{(Dark ? 1 : 0)}.{ThemeId}";

    public static WorkspaceDisplayPreference? Parse(string? value)
    {
        if (value is null || value.Length > 80) return null;
        var parts = value.Split('.');
        return parts.Length == 3 && Flag(parts[0]) is { } prefersDark && Flag(parts[1]) is { } dark && WorkspaceThemeValidator.IsValidId(parts[2])
            ? new(prefersDark, dark, parts[2])
            : null;
    }

    private static bool? Flag(string value) => value switch { "1" => true, "0" => false, _ => null };
}
