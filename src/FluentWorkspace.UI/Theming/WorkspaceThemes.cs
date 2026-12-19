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

    /// <summary>Dark-only neon theme.</summary>
    public static WorkspaceTheme Midnight { get; } = new()
    {
        Id = "midnight", Name = "Midnight", Modes = WorkspaceThemeModes.Dark, IsReadOnly = true, Radius = 22, Blur = 28,
        Dark = new() { Background = "#04050c", Surface = "#10122a", SurfaceOpacity = 60, Ink = "#f1f0ff", Muted = "#b9b6d9", Accent = "#c084fc", Accent2 = "#22d3ee", Brand = "#7c3aed", Glow1 = "#6d28d9", Glow2 = "#db2777", Glow3 = "#0891b2", Glow4 = "#4338ca", GlowOpacity = 55 },
    };

    public static IReadOnlyList<WorkspaceTheme> All { get; } = [Aurora, Ocean, Ember, Daylight, Midnight];
}
