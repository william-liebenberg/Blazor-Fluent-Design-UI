namespace FluentWorkspace.UI;

/// <summary>Raised when a theme fails validation.</summary>
public sealed class WorkspaceThemeValidationException(IReadOnlyList<string> errors)
    : Exception("The theme is not valid: " + string.Join(" ", errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}

/// <summary>
/// Scoped theme state for one user session: available themes, the active theme and an optional unsaved preview.
/// Call <see cref="LoadAsync"/> after interactive rendering starts (WorkspaceShell does this); until then only read-only themes are available.
/// </summary>
public sealed class WorkspaceThemeService
{
    private readonly IWorkspaceThemeStore store;
    private readonly WorkspaceThemeOptions options;
    private readonly IReadOnlyList<WorkspaceTheme> readOnlyThemes;
    private readonly WorkspaceTheme defaultTheme;
    private IReadOnlyList<WorkspaceTheme> customThemes = [];
    private IReadOnlyList<WorkspaceTheme> allThemes;
    private string activeId;
    private Task? loading;

    public WorkspaceThemeService(IWorkspaceThemeStore store, Microsoft.Extensions.Options.IOptions<WorkspaceThemeOptions> options)
    {
        this.store = store;
        this.options = options.Value;
        readOnlyThemes = PrepareReadOnlyThemes(this.options.Themes);
        defaultTheme = readOnlyThemes.FirstOrDefault(t => t.Id == this.options.DefaultThemeId) ?? readOnlyThemes[0];
        activeId = defaultTheme.Id;
        allThemes = readOnlyThemes;
    }

    /// <summary>Raised after any change to themes, the active theme or the preview.</summary>
    public event Action? Changed;

    /// <summary>Read-only themes followed by custom themes.</summary>
    public IReadOnlyList<WorkspaceTheme> Themes => allThemes;
    public IReadOnlyList<WorkspaceTheme> CustomThemes => customThemes;
    public WorkspaceTheme DefaultTheme => defaultTheme;
    public WorkspaceTheme ActiveTheme => Find(activeId) ?? defaultTheme;
    /// <summary>Unsaved theme shown instead of the active theme (for live editing), or <c>null</c>.</summary>
    public WorkspaceTheme? PreviewTheme { get; private set; }
    /// <summary>The theme the shell renders: the preview when set, otherwise the active theme.</summary>
    public WorkspaceTheme EffectiveTheme => PreviewTheme ?? ActiveTheme;
    public bool IsLoaded { get; private set; }
    /// <summary>Set when saved themes could not be read; read-only themes remain available.</summary>
    public string? LoadError { get; private set; }
    public int MaxCustomThemes => options.MaxCustomThemes;
    public bool CanAddCustomTheme => customThemes.Count < options.MaxCustomThemes;

    public WorkspaceTheme? Find(string? id) => id is null ? null : allThemes.FirstOrDefault(t => t.Id == id);

    /// <summary>Loads saved themes once. Safe to call from several components.</summary>
    public Task LoadAsync() => loading ??= LoadCoreAsync();

    private async Task LoadCoreAsync()
    {
        WorkspaceThemeStoreData? data = null;
        try { data = await store.LoadAsync(); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LoadError = "Saved themes could not be loaded, so only the built-in themes are available. Saving a theme replaces the unreadable data.";
        }

        if (data is not null)
        {
            var seen = readOnlyThemes.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
            var loaded = new List<WorkspaceTheme>();
            foreach (var theme in data.CustomThemes ?? [])
            {
                if (theme is null || loaded.Count >= options.MaxCustomThemes) continue;
                var candidate = WorkspaceThemeValidator.Normalize(theme with { IsReadOnly = false });
                if (WorkspaceThemeValidator.Validate(candidate).Count == 0 && seen.Add(candidate.Id)) loaded.Add(candidate);
            }
            SetCustomThemes(loaded);
            if (Find(data.ActiveThemeId) is not null) activeId = data.ActiveThemeId!;
        }

        // A remembered id (see UseInitialTheme) may name a custom theme that no longer exists.
        if (Find(activeId) is null) activeId = defaultTheme.Id;
        IsLoaded = true;
        NotifyChanged();
    }

    /// <summary>
    /// Before loading, selects a remembered theme so the first render matches the user's last choice. Custom ids render the default
    /// theme until <see cref="LoadAsync"/> resolves them; saved state wins once loaded. Does not raise <see cref="Changed"/>.
    /// </summary>
    internal void UseInitialTheme(string id)
    {
        if (loading is null && WorkspaceThemeValidator.IsValidId(id)) activeId = id;
    }

    /// <summary>Applies a theme and saves the choice. The theme stays applied if saving fails; the exception is rethrown.</summary>
    public async Task SetActiveThemeAsync(string id)
    {
        EnsureLoaded();
        if (Find(id) is null) throw new KeyNotFoundException($"Theme '{id}' was not found.");
        if (activeId == id) return;
        activeId = id;
        NotifyChanged();
        await PersistAsync(customThemes, activeId);
    }

    /// <summary>Returns an unsaved editable copy of <paramref name="basedOn"/> (or the effective theme) with both palettes filled in.</summary>
    public WorkspaceTheme CreateDraft(WorkspaceTheme? basedOn = null, string? name = null)
    {
        var source = basedOn ?? EffectiveTheme;
        return source with
        {
            Id = NewId(),
            Name = UniqueName(name ?? (basedOn is null ? "New theme" : $"{source.Name} copy"), null),
            IsReadOnly = false,
            Light = source.Light ?? defaultTheme.Light ?? WorkspaceThemes.Aurora.Light,
            Dark = source.Dark ?? defaultTheme.Dark ?? WorkspaceThemes.Aurora.Dark,
        };
    }

    /// <summary>Creates or updates a custom theme. Throws <see cref="WorkspaceThemeValidationException"/> for invalid themes; state is unchanged if saving fails.</summary>
    public async Task<WorkspaceTheme> SaveThemeAsync(WorkspaceTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        EnsureLoaded();
        theme = WorkspaceThemeValidator.Normalize(theme with { IsReadOnly = false });
        var errors = WorkspaceThemeValidator.Validate(theme).ToList();
        if (readOnlyThemes.Any(t => t.Id == theme.Id)) errors.Add("Built-in themes are read-only. Duplicate the theme to customise it.");
        if (allThemes.Any(t => t.Id != theme.Id && string.Equals(t.Name, theme.Name, StringComparison.OrdinalIgnoreCase))) errors.Add($"A theme named \"{theme.Name}\" already exists.");
        var index = customThemes.ToList().FindIndex(t => t.Id == theme.Id);
        if (index < 0 && !CanAddCustomTheme) errors.Add($"You can save up to {options.MaxCustomThemes} custom themes. Delete one first.");
        if (errors.Count > 0) throw new WorkspaceThemeValidationException(errors);

        var updated = customThemes.ToList();
        if (index < 0) updated.Add(theme); else updated[index] = theme;
        await PersistAsync(updated, activeId);
        SetCustomThemes(updated);
        NotifyChanged();
        return theme;
    }

    /// <summary>Saves a copy of any theme as a new custom theme.</summary>
    public Task<WorkspaceTheme> DuplicateThemeAsync(string id, string? name = null)
    {
        var source = Find(id) ?? throw new KeyNotFoundException($"Theme '{id}' was not found.");
        return SaveThemeAsync(CreateDraft(source, name));
    }

    /// <summary>Deletes a custom theme. If it was active, the default theme becomes active.</summary>
    public async Task DeleteThemeAsync(string id)
    {
        EnsureLoaded();
        if (readOnlyThemes.Any(t => t.Id == id)) throw new InvalidOperationException("Built-in themes cannot be deleted.");
        if (customThemes.All(t => t.Id != id)) return;
        var updated = customThemes.Where(t => t.Id != id).ToList();
        var nextActive = activeId == id ? defaultTheme.Id : activeId;
        await PersistAsync(updated, nextActive);
        SetCustomThemes(updated);
        activeId = nextActive;
        if (PreviewTheme?.Id == id) PreviewTheme = null;
        NotifyChanged();
    }

    /// <summary>Temporarily renders an unsaved theme in the shell. Pass <c>null</c> to return to the active theme. Not persisted.</summary>
    public void SetPreview(WorkspaceTheme? theme)
    {
        PreviewTheme = theme is null ? null : WorkspaceThemeValidator.Normalize(theme);
        NotifyChanged();
    }

    private void EnsureLoaded()
    {
        if (!IsLoaded) throw new InvalidOperationException("Themes are still loading. Call LoadAsync after interactive rendering starts.");
    }

    private ValueTask PersistAsync(IReadOnlyList<WorkspaceTheme> custom, string active) => store.SaveAsync(new WorkspaceThemeStoreData(custom, active));

    private void SetCustomThemes(IReadOnlyList<WorkspaceTheme> custom)
    {
        customThemes = custom;
        allThemes = [.. readOnlyThemes, .. custom];
    }

    private void NotifyChanged() => Changed?.Invoke();

    private static string NewId() => "custom-" + Guid.NewGuid().ToString("N")[..12];

    private string UniqueName(string name, string? exceptId)
    {
        name = name.Trim();
        if (name.Length == 0) name = "Theme";
        string Fit(string value, string suffix) => (value.Length + suffix.Length > WorkspaceThemeValidator.MaxNameLength ? value[..(WorkspaceThemeValidator.MaxNameLength - suffix.Length)].TrimEnd() : value) + suffix;
        bool Taken(string candidate) => allThemes.Any(t => t.Id != exceptId && string.Equals(t.Name, candidate, StringComparison.OrdinalIgnoreCase));
        var result = Fit(name, "");
        for (var i = 2; Taken(result); i++) result = Fit(name, $" {i}");
        return result;
    }

    private static IReadOnlyList<WorkspaceTheme> PrepareReadOnlyThemes(IEnumerable<WorkspaceTheme> themes)
    {
        var result = new List<WorkspaceTheme>();
        foreach (var theme in themes)
        {
            var prepared = WorkspaceThemeValidator.Normalize(theme with { IsReadOnly = true });
            var errors = WorkspaceThemeValidator.Validate(prepared);
            if (errors.Count > 0) throw new InvalidOperationException($"Configured theme '{theme.Id}' is invalid: {string.Join(" ", errors)}");
            if (result.Any(t => t.Id == prepared.Id)) throw new InvalidOperationException($"Theme id '{prepared.Id}' is configured more than once.");
            result.Add(prepared);
        }
        return result.Count > 0 ? result : [WorkspaceThemes.Aurora];
    }
}
