using System.Text.Json.Serialization;

namespace FluentWorkspace.UI;

/// <summary>Colour modes a theme provides.</summary>
[Flags]
[JsonConverter(typeof(JsonStringEnumConverter<WorkspaceThemeModes>))]
public enum WorkspaceThemeModes
{
    Light = 1,
    Dark = 2,
    Both = Light | Dark,
}

/// <summary>Token values for one colour mode. Colours are <c>#rrggbb</c>; opacities are percentages (0–100).</summary>
public sealed record WorkspaceThemePalette
{
    /// <summary>Page background behind the ambient glows.</summary>
    public required string Background { get; init; }
    /// <summary>Glass card fill colour.</summary>
    public required string Surface { get; init; }
    /// <summary>Glass card fill opacity (0–100).</summary>
    public int SurfaceOpacity { get; init; } = 60;
    /// <summary>Primary text colour.</summary>
    public required string Ink { get; init; }
    /// <summary>Secondary text colour.</summary>
    public required string Muted { get; init; }
    /// <summary>Primary accent (navigation, chart and gradient start).</summary>
    public required string Accent { get; init; }
    /// <summary>Secondary accent for gradients and graphics; not used for text.</summary>
    public required string Accent2 { get; init; }
    /// <summary>Native Fluent control brand colour (white text is drawn on it). <c>null</c> leaves Fluent's defaults untouched.</summary>
    public string? Brand { get; init; }
    public required string Glow1 { get; init; }
    public required string Glow2 { get; init; }
    public required string Glow3 { get; init; }
    public required string Glow4 { get; init; }
    /// <summary>Ambient glow opacity (0–100).</summary>
    public int GlowOpacity { get; init; } = 100;
}

/// <summary>A named workspace theme that supports light mode, dark mode or both.</summary>
public sealed record WorkspaceTheme
{
    /// <summary>Stable identifier: lowercase letters, digits and hyphens.</summary>
    public required string Id { get; init; }
    public required string Name { get; init; }
    public WorkspaceThemeModes Modes { get; init; } = WorkspaceThemeModes.Both;
    /// <summary>Required when <see cref="Modes"/> includes light.</summary>
    public WorkspaceThemePalette? Light { get; init; }
    /// <summary>Required when <see cref="Modes"/> includes dark.</summary>
    public WorkspaceThemePalette? Dark { get; init; }
    /// <summary>Card corner radius in pixels (0–32).</summary>
    public int Radius { get; init; } = 18;
    /// <summary>Glass blur in pixels (0–48). Ignored when <see cref="Glass"/> is off.</summary>
    public int Blur { get; init; } = 24;
    /// <summary>
    /// Glass surfaces: translucent, blurred cards with edge light. When <c>false</c>, cards are solid (the surface colour composited over the
    /// background at <see cref="WorkspaceThemePalette.SurfaceOpacity"/>), with no blur or specular edges. Solid surfaces are cheaper to render.
    /// </summary>
    public bool Glass { get; init; } = true;
    /// <summary>Built-in and application-provided themes are read-only; duplicate them to customise.</summary>
    [JsonIgnore] public bool IsReadOnly { get; init; }

    [JsonIgnore] public bool SupportsLight => Modes.HasFlag(WorkspaceThemeModes.Light);
    [JsonIgnore] public bool SupportsDark => Modes.HasFlag(WorkspaceThemeModes.Dark);
    [JsonIgnore] public bool SupportsBoth => SupportsLight && SupportsDark;

    /// <summary>Resolves the mode to render: the preferred mode when supported, otherwise the only supported mode.</summary>
    public bool ResolveDark(bool preferDark) => SupportsBoth ? preferDark : SupportsDark;

    /// <summary>Palette for the resolved mode.</summary>
    public WorkspaceThemePalette? PaletteFor(bool dark) => dark ? Dark : Light;
}
