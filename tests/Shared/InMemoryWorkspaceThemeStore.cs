using Microsoft.Extensions.Options;

namespace FluentWorkspace.UI.Testing;

/// <summary>Controllable in-memory <see cref="IWorkspaceThemeStore"/> for tests.</summary>
public sealed class InMemoryWorkspaceThemeStore : IWorkspaceThemeStore
{
    public WorkspaceThemeStoreData? Data { get; set; }
    public Exception? LoadException { get; set; }
    public Exception? SaveException { get; set; }
    /// <summary>When set, <see cref="LoadAsync"/> waits for this task, so tests can observe the loading state.</summary>
    public TaskCompletionSource? LoadGate { get; set; }
    public int LoadCount { get; private set; }
    public List<WorkspaceThemeStoreData> Saves { get; } = [];

    public async ValueTask<WorkspaceThemeStoreData?> LoadAsync(CancellationToken cancellationToken = default)
    {
        LoadCount++;
        if (LoadGate is not null) await LoadGate.Task;
        if (LoadException is not null) throw LoadException;
        return Data;
    }

    public ValueTask SaveAsync(WorkspaceThemeStoreData data, CancellationToken cancellationToken = default)
    {
        if (SaveException is not null) throw SaveException;
        Saves.Add(data);
        Data = data;
        return ValueTask.CompletedTask;
    }

    public WorkspaceThemeService CreateService(Action<WorkspaceThemeOptions>? configure = null)
    {
        var options = new WorkspaceThemeOptions();
        configure?.Invoke(options);
        return new WorkspaceThemeService(this, Options.Create(options));
    }

    public static WorkspaceTheme CustomTheme(string id = "custom-one", string name = "Custom one", WorkspaceThemeModes modes = WorkspaceThemeModes.Both) =>
        WorkspaceThemes.Ocean with
        {
            Id = id,
            Name = name,
            Modes = modes,
            IsReadOnly = false,
            Light = modes.HasFlag(WorkspaceThemeModes.Light) ? WorkspaceThemes.Ocean.Light : null,
            Dark = modes.HasFlag(WorkspaceThemeModes.Dark) ? WorkspaceThemes.Ocean.Dark : null,
        };
}
