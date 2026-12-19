namespace FluentWorkspace.UI;

/// <summary>Built-in read-only theme presets. Duplicate one to create an editable custom theme.</summary>
public static class WorkspaceThemes
{
    /// <summary>The default theme; matches the stylesheet defaults.</summary>
    public static WorkspaceTheme Aurora { get; } = new()
    {
        Id = "aurora", Name = "Aurora", Modes = WorkspaceThemeModes.Both, IsReadOnly = true,
        Light = new() { Background = "#eef0fa", Surface = "#ffffff", SurfaceOpacity = 55, Ink = "#1f2640", Muted = "#4a536d", Accent = "#6d5dfc", Accent2 = "#1e88e5", Brand = "#6d5dfc", Glow1 = "#c2cfff", Glow2 = "#dcc6ff", Glow3 = "#ffcfe8", Glow4 = "#b5f0f3", GlowOpacity = 100 },
        Dark = new() { Background = "#0a0f1f", Surface = "#141a30", SurfaceOpacity = 65, Ink = "#eef0ff", Muted = "#b4bdd8", Accent = "#a59bff", Accent2 = "#5cd6ff", Brand = "#6d5dfc", Glow1 = "#3346d6", Glow2 = "#733cd6", Glow3 = "#8b2d6a", Glow4 = "#0e8392", GlowOpacity = 70 },
    };

    public static WorkspaceTheme Ocean { get; } = new()
    {
        Id = "ocean", Name = "Ocean", Modes = WorkspaceThemeModes.Both, IsReadOnly = true,
        Light = new() { Background = "#eaf3f7", Surface = "#ffffff", SurfaceOpacity = 55, Ink = "#0f2a36", Muted = "#3f5a66", Accent = "#0b6e99", Accent2 = "#14b8a6", Brand = "#0b6e99", Glow1 = "#b9e3f5", Glow2 = "#c7f0e8", Glow3 = "#cfe0ff", Glow4 = "#e0f7f2", GlowOpacity = 100 },
        Dark = new() { Background = "#06141c", Surface = "#0e2430", SurfaceOpacity = 65, Ink = "#e6f6fb", Muted = "#a7c4cf", Accent = "#4cc9f0", Accent2 = "#2dd4bf", Brand = "#0b6e99", Glow1 = "#0b5f8a", Glow2 = "#0f766e", Glow3 = "#1e3a8a", Glow4 = "#155e75", GlowOpacity = 70 },
    };

    public static WorkspaceTheme Ember { get; } = new()
    {
        Id = "ember", Name = "Ember", Modes = WorkspaceThemeModes.Both, IsReadOnly = true,
        Light = new() { Background = "#fbf2ec", Surface = "#ffffff", SurfaceOpacity = 55, Ink = "#2e1a12", Muted = "#6b4a3c", Accent = "#c2410c", Accent2 = "#f59e0b", Brand = "#c2410c", Glow1 = "#ffd3bf", Glow2 = "#ffe2a8", Glow3 = "#ffc9d1", Glow4 = "#f8dcc8", GlowOpacity = 100 },
        Dark = new() { Background = "#160c08", Surface = "#2a1710", SurfaceOpacity = 65, Ink = "#fff1ea", Muted = "#d8b9aa", Accent = "#fb923c", Accent2 = "#fbbf24", Brand = "#c2410c", Glow1 = "#9a3412", Glow2 = "#b45309", Glow3 = "#9f1239", Glow4 = "#7c2d12", GlowOpacity = 60 },
    };

    /// <summary>Light-only neutral theme with tighter corners and lighter blur.</summary>
    public static WorkspaceTheme Daylight { get; } = new()
    {
        Id = "daylight", Name = "Daylight", Modes = WorkspaceThemeModes.Light, IsReadOnly = true, Radius = 12, Blur = 16,
        Light = new() { Background = "#f4f6fa", Surface = "#ffffff", SurfaceOpacity = 70, Ink = "#18212f", Muted = "#4b5565", Accent = "#2563eb", Accent2 = "#0891b2", Brand = "#2563eb", Glow1 = "#dbe7ff", Glow2 = "#e0f2fe", Glow3 = "#ede9fe", Glow4 = "#e6fffa", GlowOpacity = 100 },
    };

    /// <summary>Dark-only glass theme with violet and cyan accents.</summary>
    public static WorkspaceTheme Midnight { get; } = new()
    {
        Id = "midnight", Name = "Midnight", Modes = WorkspaceThemeModes.Dark, IsReadOnly = true, Radius = 22, Blur = 28,
        Dark = new() { Background = "#04050c", Surface = "#10122a", SurfaceOpacity = 60, Ink = "#f1f0ff", Muted = "#b9b6d9", Accent = "#c084fc", Accent2 = "#22d3ee", Brand = "#7c3aed", Glow1 = "#6d28d9", Glow2 = "#db2777", Glow3 = "#0891b2", Glow4 = "#4338ca", GlowOpacity = 55 },
    };

    /// <summary>Solid theme: cool slate and frost-blue cards over soft polar glows.</summary>
    public static WorkspaceTheme Nordic { get; } = new()
    {
        Id = "nordic", Name = "Nordic", Modes = WorkspaceThemeModes.Both, IsReadOnly = true, Style = WorkspaceThemeStyle.Solid, Radius = 16, Blur = 0,
        Light = new() { Background = "#e6ecf2", Surface = "#fbfcfe", SurfaceOpacity = 100, Ink = "#1b2733", Muted = "#4a5866", Accent = "#3b6e8f", Accent2 = "#3f8273", Brand = "#2f5f7f", Glow1 = "#cddff0", Glow2 = "#d3e8e1", Glow3 = "#e2def2", Glow4 = "#d6e9f7", GlowOpacity = 85 },
        Dark = new() { Background = "#0e141b", Surface = "#19222c", SurfaceOpacity = 100, Ink = "#e8eef4", Muted = "#a9b7c4", Accent = "#88c0d0", Accent2 = "#a3be8c", Brand = "#3b6e8f", Glow1 = "#1f4256", Glow2 = "#24463b", Glow3 = "#352f52", Glow4 = "#1d3b55", GlowOpacity = 55 },
    };

    /// <summary>Solid theme: warm sand and terracotta cards with generous corners over sunset glows.</summary>
    public static WorkspaceTheme Sandstone { get; } = new()
    {
        Id = "sandstone", Name = "Sandstone", Modes = WorkspaceThemeModes.Both, IsReadOnly = true, Style = WorkspaceThemeStyle.Solid, Radius = 20, Blur = 0,
        Light = new() { Background = "#f4ede3", Surface = "#fffaf2", SurfaceOpacity = 100, Ink = "#2b2118", Muted = "#5e4f40", Accent = "#b0502a", Accent2 = "#2f7d6d", Brand = "#9c4522", Glow1 = "#f3d6bc", Glow2 = "#ece0bd", Glow3 = "#f2cdc2", Glow4 = "#d5e6d6", GlowOpacity = 90 },
        Dark = new() { Background = "#16110c", Surface = "#241c15", SurfaceOpacity = 100, Ink = "#f6ede2", Muted = "#cdbba6", Accent = "#f0a072", Accent2 = "#7cc7b2", Brand = "#9c4522", Glow1 = "#6b3517", Glow2 = "#5a4a1c", Glow3 = "#6b2a2a", Glow4 = "#1f4a40", GlowOpacity = 55 },
    };

    /// <summary>Flat theme: plain backgrounds, opaque cards with hairline borders and tight corners. No glows, gradients or blur.</summary>
    public static WorkspaceTheme Paper { get; } = new()
    {
        Id = "paper", Name = "Paper", Modes = WorkspaceThemeModes.Both, IsReadOnly = true, Style = WorkspaceThemeStyle.Flat, Radius = 8, Blur = 0,
        Light = new() { Background = "#f3f4f6", Surface = "#ffffff", SurfaceOpacity = 100, Ink = "#1a1d23", Muted = "#4e5563", Accent = "#2563eb", Accent2 = "#0d9488", Brand = "#2563eb", Glow1 = "#f3f4f6", Glow2 = "#f3f4f6", Glow3 = "#f3f4f6", Glow4 = "#f3f4f6", GlowOpacity = 0 },
        Dark = new() { Background = "#131519", Surface = "#1d2026", SurfaceOpacity = 100, Ink = "#eceef2", Muted = "#a8afbc", Accent = "#7aa2ff", Accent2 = "#2dd4bf", Brand = "#2563eb", Glow1 = "#131519", Glow2 = "#131519", Glow3 = "#131519", Glow4 = "#131519", GlowOpacity = 0 },
    };

    /// <summary>Flat theme: monochrome zinc greys with an emerald accent and near-square corners.</summary>
    public static WorkspaceTheme Graphite { get; } = new()
    {
        Id = "graphite", Name = "Graphite", Modes = WorkspaceThemeModes.Both, IsReadOnly = true, Style = WorkspaceThemeStyle.Flat, Radius = 4, Blur = 0,
        Light = new() { Background = "#f4f4f5", Surface = "#ffffff", SurfaceOpacity = 100, Ink = "#18181b", Muted = "#52525b", Accent = "#047857", Accent2 = "#2563eb", Brand = "#047857", Glow1 = "#f4f4f5", Glow2 = "#f4f4f5", Glow3 = "#f4f4f5", Glow4 = "#f4f4f5", GlowOpacity = 0 },
        Dark = new() { Background = "#0e0e10", Surface = "#19191c", SurfaceOpacity = 100, Ink = "#f4f4f5", Muted = "#a1a1aa", Accent = "#34d399", Accent2 = "#60a5fa", Brand = "#047857", Glow1 = "#0e0e10", Glow2 = "#0e0e10", Glow3 = "#0e0e10", Glow4 = "#0e0e10", GlowOpacity = 0 },
    };

    /// <summary>Light-only flat theme: warm off-white linen with a berry accent, like an editorial page.</summary>
    public static WorkspaceTheme Linen { get; } = new()
    {
        Id = "linen", Name = "Linen", Modes = WorkspaceThemeModes.Light, IsReadOnly = true, Style = WorkspaceThemeStyle.Flat, Radius = 10, Blur = 0,
        Light = new() { Background = "#f6f1e9", Surface = "#fffdf9", SurfaceOpacity = 100, Ink = "#2a2420", Muted = "#5c534b", Accent = "#9b2f55", Accent2 = "#3f6e5a", Brand = "#9b2f55", Glow1 = "#f6f1e9", Glow2 = "#f6f1e9", Glow3 = "#f6f1e9", Glow4 = "#f6f1e9", GlowOpacity = 0 },
    };

    /// <summary>Neon theme: deep magenta and cyan glow over a faint grid.</summary>
    public static WorkspaceTheme Synthwave { get; } = new()
    {
        Id = "synthwave", Name = "Synthwave", Modes = WorkspaceThemeModes.Both, IsReadOnly = true, Style = WorkspaceThemeStyle.Neon, Radius = 14, Blur = 0,
        Light = new() { Background = "#f7f2ff", Surface = "#ffffff", SurfaceOpacity = 92, Ink = "#1d1033", Muted = "#56467a", Accent = "#c0169a", Accent2 = "#0891b2", Brand = "#a3128a", Glow1 = "#e9d5ff", Glow2 = "#ffd1f3", Glow3 = "#c9f3ff", Glow4 = "#ddd6fe", GlowOpacity = 70 },
        Dark = new() { Background = "#07040f", Surface = "#120a24", SurfaceOpacity = 92, Ink = "#f7f2ff", Muted = "#c4b6e2", Accent = "#ff4fd8", Accent2 = "#22e5ff", Brand = "#b0128f", Glow1 = "#5b21b6", Glow2 = "#be185d", Glow3 = "#0e7490", Glow4 = "#3730a3", GlowOpacity = 45 },
    };

    /// <summary>Dark-only neon theme: electric cyan circuitry with amber highlights and sharp corners.</summary>
    public static WorkspaceTheme Circuit { get; } = new()
    {
        Id = "circuit", Name = "Circuit", Modes = WorkspaceThemeModes.Dark, IsReadOnly = true, Style = WorkspaceThemeStyle.Neon, Radius = 4, Blur = 0,
        Dark = new() { Background = "#02080d", Surface = "#06131c", SurfaceOpacity = 94, Ink = "#e6fbff", Muted = "#9cc3cf", Accent = "#18e0ff", Accent2 = "#ff9a2e", Brand = "#0369a1", Glow1 = "#0e4a63", Glow2 = "#7a3a0a", Glow3 = "#083344", Glow4 = "#0c4a6e", GlowOpacity = 40 },
    };

    /// <summary>Neon theme: acid-lime glow with ultraviolet highlights.</summary>
    public static WorkspaceTheme Volt { get; } = new()
    {
        Id = "volt", Name = "Volt", Modes = WorkspaceThemeModes.Both, IsReadOnly = true, Style = WorkspaceThemeStyle.Neon, Radius = 10, Blur = 0,
        Light = new() { Background = "#f3f9ea", Surface = "#ffffff", SurfaceOpacity = 94, Ink = "#14210a", Muted = "#44553a", Accent = "#4d7c0f", Accent2 = "#7c3aed", Brand = "#3f6212", Glow1 = "#d9f99d", Glow2 = "#e9d5ff", Glow3 = "#bbf7d0", Glow4 = "#ede9fe", GlowOpacity = 60 },
        Dark = new() { Background = "#040802", Surface = "#0c1507", SurfaceOpacity = 92, Ink = "#f3ffe6", Muted = "#b5c9a3", Accent = "#a3ff12", Accent2 = "#c084fc", Brand = "#3f6212", Glow1 = "#3f6212", Glow2 = "#5b21b6", Glow3 = "#14532d", Glow4 = "#4c1d95", GlowOpacity = 40 },
    };

    /// <summary>All presets, grouped by surface style: glass, solid, flat, then neon.</summary>
    public static IReadOnlyList<WorkspaceTheme> All { get; } = [Aurora, Ocean, Ember, Daylight, Midnight, Nordic, Sandstone, Paper, Graphite, Linen, Synthwave, Circuit, Volt];
}
