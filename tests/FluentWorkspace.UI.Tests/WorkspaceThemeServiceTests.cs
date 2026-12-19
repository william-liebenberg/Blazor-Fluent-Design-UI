using FluentWorkspace.UI.Testing;

namespace FluentWorkspace.UI.Tests;

public class WorkspaceThemeServiceTests
{
    private readonly InMemoryWorkspaceThemeStore store = new();

    private async Task<WorkspaceThemeService> LoadedServiceAsync(Action<WorkspaceThemeOptions>? configure = null)
    {
        var service = store.CreateService(configure);
        await service.LoadAsync();
        return service;
    }

    [Fact]
    public void Starts_with_read_only_presets_and_default_theme_before_loading()
    {
        var service = store.CreateService();

        Assert.False(service.IsLoaded);
        Assert.Equal(WorkspaceThemes.All.Select(t => t.Id), service.Themes.Select(t => t.Id));
        Assert.All(service.Themes, t => Assert.True(t.IsReadOnly));
        Assert.Equal("aurora", service.ActiveTheme.Id);
        Assert.Same(service.ActiveTheme, service.EffectiveTheme);
        Assert.Equal(0, store.LoadCount);
    }

    [Theory]
    [InlineData("ocean", "ocean")]
    [InlineData("missing", "aurora")]
    public void Uses_configured_default_theme_or_falls_back_to_first(string defaultId, string expected) =>
        Assert.Equal(expected, store.CreateService(o => o.DefaultThemeId = defaultId).ActiveTheme.Id);

    [Fact]
    public void Falls_back_to_aurora_when_no_themes_are_configured()
    {
        var service = store.CreateService(o => o.Themes.Clear());

        Assert.Equal(["aurora"], service.Themes.Select(t => t.Id));
    }

    [Fact]
    public void Rejects_invalid_or_duplicate_configured_themes()
    {
        Assert.Throws<InvalidOperationException>(() => store.CreateService(o => o.Themes.Add(WorkspaceThemes.Ocean with { Id = "broken", Name = "" })));
        Assert.Throws<InvalidOperationException>(() => store.CreateService(o => o.Themes.Add(WorkspaceThemes.Ocean with { Name = "Ocean again" })));
    }

    [Fact]
    public async Task LoadAsync_reads_the_store_once_and_notifies()
    {
        var service = store.CreateService();
        var changes = 0;
        service.Changed += () => changes++;

        await Task.WhenAll(service.LoadAsync(), service.LoadAsync());
        await service.LoadAsync();

        Assert.True(service.IsLoaded);
        Assert.Equal(1, store.LoadCount);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void UseInitialTheme_selects_a_remembered_read_only_theme_before_loading()
    {
        var service = store.CreateService();
        var changes = 0;
        service.Changed += () => changes++;

        service.UseInitialTheme("ember");

        Assert.Equal("ember", service.ActiveTheme.Id);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task UseInitialTheme_resolves_a_remembered_custom_theme_once_loaded()
    {
        var custom = InMemoryWorkspaceThemeStore.CustomTheme();
        store.Data = new([custom], null);
        var service = store.CreateService();

        service.UseInitialTheme(custom.Id);
        Assert.Equal("aurora", service.ActiveTheme.Id);
        await service.LoadAsync();

        Assert.Equal(custom.Id, service.ActiveTheme.Id);
    }

    [Fact]
    public async Task UseInitialTheme_falls_back_to_the_default_when_the_remembered_theme_is_gone()
    {
        var service = store.CreateService();

        service.UseInitialTheme("custom-000000000000");
        await service.LoadAsync();

        Assert.Equal("aurora", service.ActiveTheme.Id);
        await service.SetActiveThemeAsync("aurora");
        Assert.Empty(store.Saves);
    }

    [Fact]
    public async Task Saved_state_wins_over_the_remembered_theme_and_late_hints_are_ignored()
    {
        store.Data = new([], "ocean");
        var service = store.CreateService();

        service.UseInitialTheme("ember");
        await service.LoadAsync();
        service.UseInitialTheme("midnight");

        Assert.Equal("ocean", service.ActiveTheme.Id);
    }

    [Fact]
    public async Task LoadAsync_restores_custom_themes_and_active_theme()
    {
        var custom = InMemoryWorkspaceThemeStore.CustomTheme() with { Name = "  Mine  ", IsReadOnly = true };
        store.Data = new([custom], custom.Id);

        var service = await LoadedServiceAsync();

        var loaded = Assert.Single(service.CustomThemes);
        Assert.Equal("Mine", loaded.Name);
        Assert.False(loaded.IsReadOnly);
        Assert.Equal(custom.Id, service.ActiveTheme.Id);
        Assert.Equal(WorkspaceThemes.All.Count + 1, service.Themes.Count);
    }

    [Fact]
    public async Task LoadAsync_skips_invalid_duplicate_and_excess_themes()
    {
        store.Data = new(
        [
            InMemoryWorkspaceThemeStore.CustomTheme("custom-a", "A"),
            null!,
            InMemoryWorkspaceThemeStore.CustomTheme("custom-b", ""),
            InMemoryWorkspaceThemeStore.CustomTheme("aurora", "Shadow"),
            InMemoryWorkspaceThemeStore.CustomTheme("custom-a", "A again"),
            InMemoryWorkspaceThemeStore.CustomTheme("custom-c", "C"),
            InMemoryWorkspaceThemeStore.CustomTheme("custom-d", "D"),
        ], "custom-d");

        var service = await LoadedServiceAsync(o => o.MaxCustomThemes = 2);

        Assert.Equal(["custom-a", "custom-c"], service.CustomThemes.Select(t => t.Id));
        Assert.Equal("aurora", service.ActiveTheme.Id);
    }

    [Fact]
    public async Task LoadAsync_keeps_built_in_themes_when_store_fails()
    {
        store.LoadException = new InvalidOperationException("corrupt");

        var service = await LoadedServiceAsync();

        Assert.True(service.IsLoaded);
        Assert.NotNull(service.LoadError);
        Assert.Equal(WorkspaceThemes.All.Count, service.Themes.Count);
    }

    [Fact]
    public async Task Mutations_require_loading_first()
    {
        var service = store.CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SetActiveThemeAsync("ocean"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SaveThemeAsync(InMemoryWorkspaceThemeStore.CustomTheme()));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteThemeAsync("custom-one"));
    }

    [Fact]
    public async Task SetActiveThemeAsync_applies_persists_and_notifies()
    {
        var service = await LoadedServiceAsync();
        var changes = 0;
        service.Changed += () => changes++;

        await service.SetActiveThemeAsync("ocean");

        Assert.Equal("ocean", service.ActiveTheme.Id);
        Assert.Equal("ocean", Assert.Single(store.Saves).ActiveThemeId);
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task SetActiveThemeAsync_ignores_the_current_theme_and_rejects_unknown_ids()
    {
        var service = await LoadedServiceAsync();

        await service.SetActiveThemeAsync("aurora");
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SetActiveThemeAsync("missing"));

        Assert.Empty(store.Saves);
    }

    [Fact]
    public async Task SetActiveThemeAsync_keeps_theme_applied_when_saving_fails()
    {
        var service = await LoadedServiceAsync();
        store.SaveException = new IOException("quota");

        await Assert.ThrowsAsync<IOException>(() => service.SetActiveThemeAsync("ember"));

        Assert.Equal("ember", service.ActiveTheme.Id);
    }

    [Fact]
    public async Task SaveThemeAsync_adds_then_updates_custom_theme()
    {
        var service = await LoadedServiceAsync();

        var created = await service.SaveThemeAsync(InMemoryWorkspaceThemeStore.CustomTheme() with { Name = " Mine " });
        await service.SaveThemeAsync(created with { Name = "Renamed", Radius = 8 });

        var saved = Assert.Single(service.CustomThemes);
        Assert.Equal("Renamed", saved.Name);
        Assert.Equal(8, saved.Radius);
        Assert.False(saved.IsReadOnly);
        Assert.Equal("Mine", created.Name);
        Assert.Equal(2, store.Saves.Count);
        Assert.Equal("Renamed", Assert.Single(store.Data!.CustomThemes).Name);
    }

    [Fact]
    public async Task SaveThemeAsync_rejects_built_in_ids_duplicate_names_and_invalid_themes()
    {
        var service = await LoadedServiceAsync();

        var builtIn = await Assert.ThrowsAsync<WorkspaceThemeValidationException>(() => service.SaveThemeAsync(WorkspaceThemes.Ocean with { Name = "Ocean edit" }));
        var duplicateName = await Assert.ThrowsAsync<WorkspaceThemeValidationException>(() => service.SaveThemeAsync(InMemoryWorkspaceThemeStore.CustomTheme() with { Name = "aurora" }));
        var invalid = await Assert.ThrowsAsync<WorkspaceThemeValidationException>(() => service.SaveThemeAsync(InMemoryWorkspaceThemeStore.CustomTheme() with { Name = "" }));

        Assert.Contains("Built-in themes are read-only. Duplicate the theme to customise it.", builtIn.Errors);
        Assert.Contains("A theme named \"aurora\" already exists.", duplicateName.Errors);
        Assert.Contains("Enter a theme name.", invalid.Errors);
        Assert.Empty(service.CustomThemes);
        Assert.Empty(store.Saves);
    }

    [Fact]
    public async Task SaveThemeAsync_leaves_state_unchanged_when_store_fails()
    {
        var service = await LoadedServiceAsync();
        store.SaveException = new IOException("quota");

        await Assert.ThrowsAsync<IOException>(() => service.SaveThemeAsync(InMemoryWorkspaceThemeStore.CustomTheme()));

        Assert.Empty(service.CustomThemes);
        Assert.Equal(WorkspaceThemes.All.Count, service.Themes.Count);
    }

    [Fact]
    public async Task SaveThemeAsync_enforces_custom_theme_limit_for_new_themes_only()
    {
        var service = await LoadedServiceAsync(o => o.MaxCustomThemes = 1);
        var first = await service.SaveThemeAsync(InMemoryWorkspaceThemeStore.CustomTheme("custom-a", "A"));

        var error = await Assert.ThrowsAsync<WorkspaceThemeValidationException>(() => service.SaveThemeAsync(InMemoryWorkspaceThemeStore.CustomTheme("custom-b", "B")));
        await service.SaveThemeAsync(first with { Name = "A updated" });

        Assert.False(service.CanAddCustomTheme);
        Assert.Contains("You can save up to 1 custom themes. Delete one first.", error.Errors);
        Assert.Equal("A updated", Assert.Single(service.CustomThemes).Name);
    }

    [Fact]
    public async Task DuplicateThemeAsync_saves_an_editable_copy_with_a_unique_name()
    {
        var service = await LoadedServiceAsync();

        var first = await service.DuplicateThemeAsync("aurora");
        var second = await service.DuplicateThemeAsync("aurora");

        Assert.Equal("Aurora copy", first.Name);
        Assert.Equal("Aurora copy 2", second.Name);
        Assert.StartsWith("custom-", first.Id);
        Assert.NotEqual(first.Id, second.Id);
        Assert.False(first.IsReadOnly);
        Assert.Equal(WorkspaceThemes.Aurora.Light, first.Light);
        Assert.Equal(WorkspaceThemes.Aurora.Dark, first.Dark);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DuplicateThemeAsync("missing"));
    }

    [Fact]
    public void CreateDraft_fills_the_missing_palette_and_fits_long_names()
    {
        var service = store.CreateService();

        var draft = service.CreateDraft(WorkspaceThemes.Daylight);
        var longName = service.CreateDraft(name: new string('x', 60));

        Assert.Equal(WorkspaceThemeModes.Light, draft.Modes);
        Assert.Equal("Daylight copy", draft.Name);
        Assert.Equal(WorkspaceThemes.Aurora.Dark, draft.Dark);
        Assert.Equal(WorkspaceThemeValidator.MaxNameLength, longName.Name.Length);
        Assert.Empty(WorkspaceThemeValidator.Validate(draft));
    }

    [Fact]
    public async Task DeleteThemeAsync_removes_theme_and_falls_back_to_default_when_active()
    {
        var service = await LoadedServiceAsync();
        var theme = await service.SaveThemeAsync(InMemoryWorkspaceThemeStore.CustomTheme());
        await service.SetActiveThemeAsync(theme.Id);
        service.SetPreview(theme);

        await service.DeleteThemeAsync(theme.Id);

        Assert.Empty(service.CustomThemes);
        Assert.Equal("aurora", service.ActiveTheme.Id);
        Assert.Null(service.PreviewTheme);
        Assert.Equal("aurora", store.Data!.ActiveThemeId);
    }

    [Fact]
    public async Task DeleteThemeAsync_rejects_built_in_themes_and_ignores_unknown_ids()
    {
        var service = await LoadedServiceAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteThemeAsync("ocean"));
        await service.DeleteThemeAsync("custom-missing");

        Assert.Empty(store.Saves);
    }

    [Fact]
    public async Task DeleteThemeAsync_keeps_theme_when_store_fails()
    {
        var service = await LoadedServiceAsync();
        var theme = await service.SaveThemeAsync(InMemoryWorkspaceThemeStore.CustomTheme());
        store.SaveException = new IOException("quota");

        await Assert.ThrowsAsync<IOException>(() => service.DeleteThemeAsync(theme.Id));

        Assert.Single(service.CustomThemes);
    }

    [Fact]
    public void SetPreview_overrides_effective_theme_without_persisting()
    {
        var service = store.CreateService();
        var changes = 0;
        service.Changed += () => changes++;

        service.SetPreview(InMemoryWorkspaceThemeStore.CustomTheme() with { Name = "  Draft  " });

        Assert.Equal("Draft", service.EffectiveTheme.Name);
        Assert.Equal("aurora", service.ActiveTheme.Id);

        service.SetPreview(null);

        Assert.Equal("aurora", service.EffectiveTheme.Id);
        Assert.Equal(2, changes);
        Assert.Empty(store.Saves);
    }
}
