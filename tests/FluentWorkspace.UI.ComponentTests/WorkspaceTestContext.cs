using AngleSharp.Dom;
using FluentWorkspace.UI.Testing;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace FluentWorkspace.UI.ComponentTests;

/// <summary>bUnit context with Fluent UI and workspace services, loose JS interop and an in-memory theme store.</summary>
public abstract class WorkspaceTestContext : BunitContext
{
    protected WorkspaceTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IWorkspaceThemeStore>(Store);
        Services.AddFluentWorkspace();
    }

    protected InMemoryWorkspaceThemeStore Store { get; } = new();

    protected WorkspaceThemeService Themes => Services.GetRequiredService<WorkspaceThemeService>();

    /// <summary>Finds a Fluent button by accessible name: its aria-label, or its text when it has no aria-label.</summary>
    protected static IElement Button(IRenderedComponent<IComponent> cut, string name) =>
        cut.FindAll("fluent-button").Single(b => b.GetAttribute("aria-label") is { } label ? label == name : b.TextContent.Trim() == name);

    protected static bool HasButton(IRenderedComponent<IComponent> cut, string name) =>
        cut.FindAll("fluent-button").Any(b => b.GetAttribute("aria-label") is { } label ? label == name : b.TextContent.Trim() == name);
}
