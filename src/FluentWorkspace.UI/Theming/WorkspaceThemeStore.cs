using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace FluentWorkspace.UI;

/// <summary>Persisted theme state: the user's custom themes and the selected theme.</summary>
public sealed record WorkspaceThemeStoreData(IReadOnlyList<WorkspaceTheme> CustomThemes, string? ActiveThemeId)
{
    public int Version { get; init; } = 1;
}

/// <summary>
/// Persists custom themes and the active theme. The default implementation uses browser localStorage;
/// register your own scoped implementation (for example per-user server storage) to replace it.
/// </summary>
public interface IWorkspaceThemeStore
{
    /// <summary>Returns saved state, or <c>null</c> when nothing has been saved.</summary>
    ValueTask<WorkspaceThemeStoreData?> LoadAsync(CancellationToken cancellationToken = default);
    ValueTask SaveAsync(WorkspaceThemeStoreData data, CancellationToken cancellationToken = default);
}

/// <summary>Stores theme state as JSON in browser localStorage. Only call after interactive rendering has started.</summary>
public sealed class BrowserWorkspaceThemeStore(IJSRuntime js, IOptions<WorkspaceThemeOptions> options) : IWorkspaceThemeStore
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private string Key => options.Value.StorageKey;

    public async ValueTask<WorkspaceThemeStoreData?> LoadAsync(CancellationToken cancellationToken = default)
    {
        string? json;
        try { json = await js.InvokeAsync<string?>("localStorage.getItem", cancellationToken, Key); }
        catch (JSDisconnectedException) { return null; } // Circuit gone; nothing left to render.
        return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<WorkspaceThemeStoreData>(json, Json);
    }

    public async ValueTask SaveAsync(WorkspaceThemeStoreData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        try { await js.InvokeVoidAsync("localStorage.setItem", cancellationToken, Key, JsonSerializer.Serialize(data, Json)); }
        catch (JSDisconnectedException) { } // Circuit gone; the browser can no longer be reached.
    }
}

/// <summary>Configures the themes offered to users.</summary>
public sealed class WorkspaceThemeOptions
{
    /// <summary>localStorage key used by <see cref="BrowserWorkspaceThemeStore"/>. Use a unique key per application on the same origin.</summary>
    public string StorageKey { get; set; } = "fluent-workspace-themes";

    /// <summary>Read-only themes offered to every user. Defaults to <see cref="WorkspaceThemes.All"/>; add brand themes or clear the list.</summary>
    public IList<WorkspaceTheme> Themes { get; } = [.. WorkspaceThemes.All];

    /// <summary>Theme used until the user chooses one. Must match an entry in <see cref="Themes"/>; falls back to the first theme.</summary>
    public string DefaultThemeId { get; set; } = WorkspaceThemes.Aurora.Id;

    /// <summary>Maximum number of custom themes a user can save.</summary>
    public int MaxCustomThemes { get; set; } = 30;
}
