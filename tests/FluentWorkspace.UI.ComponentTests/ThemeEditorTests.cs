using FluentWorkspace.UI.Components;
using FluentWorkspace.UI.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

namespace FluentWorkspace.UI.ComponentTests;

public class ThemeEditorTests : WorkspaceTestContext
{
    private static readonly WorkspaceTheme Custom = InMemoryWorkspaceThemeStore.CustomTheme();

    private IRenderedComponent<ThemeEditor> RenderLoaded(Action<ComponentParameterCollectionBuilder<ThemeEditor>>? parameters = null)
    {
        var cut = Render<ThemeEditor>(parameters ?? (_ => { }));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".fw-theme-tile")));
        return cut;
    }

    private static Task SetNameAsync(IRenderedComponent<ThemeEditor> cut, string name)
    {
        var input = cut.FindComponents<FluentTextInput>().Single(c => c.Instance.Label == "Name");
        return cut.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync(name));
    }

    [Fact]
    public void Shows_loading_state_until_themes_are_loaded()
    {
        Store.LoadGate = new();

        var cut = Render<ThemeEditor>();

        Assert.Contains("Loading themes…", cut.Find("[role=status]").TextContent);
        Assert.Empty(cut.FindAll(".fw-theme-tile"));
        Store.LoadGate.SetResult();
        cut.WaitForAssertion(() => Assert.Equal(WorkspaceThemes.All.Count, cut.FindAll(".fw-theme-tile").Count));
    }

    [Fact]
    public void Lists_themes_and_offers_edit_and_delete_only_for_custom_themes()
    {
        Store.Data = new([Custom], Custom.Id);

        var cut = RenderLoaded();

        Assert.Equal(WorkspaceThemes.All.Count + 1, cut.FindAll(".fw-theme-tile").Count);
        Assert.Equal("true", cut.Find(".fw-theme-tile.active").GetAttribute("aria-current"));
        Assert.Contains(Custom.Name, cut.Find(".fw-theme-tile.active h3").TextContent);
        Assert.True(HasButton(cut, $"Edit {Custom.Name}"));
        Assert.True(HasButton(cut, $"Delete {Custom.Name}"));
        Assert.False(HasButton(cut, "Edit Aurora"));
        Assert.False(HasButton(cut, "Delete Aurora"));
        Assert.True(HasButton(cut, "Duplicate Aurora"));
    }

    [Fact]
    public void Warns_when_saved_themes_cannot_be_loaded()
    {
        Store.LoadException = new InvalidOperationException("corrupt");

        var cut = RenderLoaded();

        Assert.Contains("Saved themes unavailable", cut.Markup);
        Assert.Equal(WorkspaceThemes.All.Count, cut.FindAll(".fw-theme-tile").Count);
    }

    [Fact]
    public void Duplicate_opens_a_draft_with_live_preview_and_cancel_restores()
    {
        var cut = RenderLoaded();

        Button(cut, "Duplicate Ocean").Click();

        Assert.Contains("New theme", cut.Find(".fw-theme-form-card").TextContent);
        Assert.Equal("Ocean copy", Themes.PreviewTheme?.Name);
        Assert.Equal("Ocean copy", Themes.EffectiveTheme.Name);

        Button(cut, "Cancel").Click();

        Assert.Empty(cut.FindAll(".fw-theme-form-card"));
        Assert.Null(Themes.PreviewTheme);
        Assert.Empty(Store.Saves);
    }

    [Fact]
    public async Task Turning_off_live_preview_restores_the_active_theme()
    {
        var cut = RenderLoaded();
        Button(cut, "New theme").Click();
        var toggle = cut.FindComponents<FluentSwitch>().Single(s => s.Instance.Label == "Preview on this workspace");

        await cut.InvokeAsync(() => toggle.Instance.ValueChanged.InvokeAsync(false));

        Assert.Null(Themes.PreviewTheme);
        Assert.Single(cut.FindAll(".fw-theme-form-card"));
    }

    [Fact]
    public void Create_saves_the_theme_and_raises_OnThemeSaved()
    {
        WorkspaceTheme? saved = null;
        var cut = RenderLoaded(p => p.Add(x => x.OnThemeSaved, t => saved = t));

        Button(cut, "New theme").Click();
        Button(cut, "Create theme").Click();

        var theme = Assert.Single(Themes.CustomThemes);
        Assert.Equal("New theme", theme.Name);
        Assert.Equal(theme, saved);
        Assert.Null(Themes.PreviewTheme);
        Assert.Contains("Theme created", cut.Markup);
        Assert.Empty(cut.FindAll(".fw-theme-form-card"));
        Assert.Equal(WorkspaceThemes.All.Count + 1, cut.FindAll(".fw-theme-tile").Count);
    }

    [Fact]
    public async Task Invalid_name_shows_errors_and_saves_nothing()
    {
        var cut = RenderLoaded();
        Button(cut, "New theme").Click();

        await SetNameAsync(cut, "   ");
        Button(cut, "Create theme").Click();

        var alert = cut.Find("[role=alert]");
        Assert.Contains("Theme not saved", alert.TextContent);
        Assert.Contains("Enter a theme name.", alert.TextContent);
        Assert.Empty(Themes.CustomThemes);
        Assert.Empty(Store.Saves);
    }

    [Fact]
    public async Task Duplicate_name_is_rejected_by_the_service_and_the_draft_is_kept()
    {
        var cut = RenderLoaded();
        Button(cut, "New theme").Click();

        await SetNameAsync(cut, "aurora");
        Button(cut, "Create theme").Click();

        Assert.Contains("A theme named \"aurora\" already exists.", cut.Find("[role=alert]").TextContent);
        Assert.Single(cut.FindAll(".fw-theme-form-card"));
    }

    [Fact]
    public void Storage_failure_keeps_the_draft_and_explains()
    {
        var cut = RenderLoaded();
        Store.SaveException = new IOException("quota");
        Button(cut, "New theme").Click();

        Button(cut, "Create theme").Click();

        Assert.Contains("The theme could not be saved. Your changes are still here; try again.", cut.Find("[role=alert]").TextContent);
        Assert.Single(cut.FindAll(".fw-theme-form-card"));
        Assert.Empty(Themes.CustomThemes);
    }

    [Fact]
    public async Task Edit_updates_the_existing_custom_theme()
    {
        Store.Data = new([Custom], "aurora");
        var cut = RenderLoaded();

        Button(cut, $"Edit {Custom.Name}").Click();
        Assert.Contains($"Edit {Custom.Name}", cut.Find(".fw-theme-form-card").TextContent);
        await SetNameAsync(cut, "Renamed");
        Button(cut, "Save theme").Click();

        var theme = Assert.Single(Themes.CustomThemes);
        Assert.Equal(Custom.Id, theme.Id);
        Assert.Equal("Renamed", theme.Name);
        Assert.Contains("Theme saved", cut.Markup);
    }

    [Fact]
    public async Task Choosing_a_single_mode_hides_palette_switch_and_previews_that_mode()
    {
        var cut = RenderLoaded();
        Button(cut, "New theme").Click();
        Assert.Contains("Palette to edit", cut.Markup);
        var modes = cut.FindComponent<FluentRadioGroup<WorkspaceThemeModes>>();

        await cut.InvokeAsync(() => modes.Instance.ValueChanged.InvokeAsync(WorkspaceThemeModes.Dark));

        Assert.DoesNotContain("Palette to edit", cut.Markup);
        Assert.Equal(WorkspaceThemeModes.Dark, Themes.PreviewTheme?.Modes);
        Assert.Single(cut.FindAll(".fw-contrast-list"));
        Assert.Equal("Dark palette contrast", cut.Find(".fw-contrast-list").GetAttribute("aria-label"));
    }

    [Fact]
    public async Task Choosing_a_non_glass_style_hides_blur_previews_solid_cards_and_saves()
    {
        var cut = RenderLoaded();
        Button(cut, "New theme").Click();
        Assert.Contains("Glass blur", cut.Markup);
        var style = cut.FindComponents<FluentRadioGroup<WorkspaceThemeStyle>>().Single(s => s.Instance.Label == "Surface style");

        await cut.InvokeAsync(() => style.Instance.ValueChanged.InvokeAsync(WorkspaceThemeStyle.Solid));

        Assert.DoesNotContain("Glass blur", cut.Markup);
        Assert.False(Themes.PreviewTheme?.Glass);
        Assert.Contains("--p-blur:0px", cut.Find(".fw-theme-preview").GetAttribute("style"));
        Button(cut, "Create theme").Click();
        Assert.Equal(WorkspaceThemeStyle.Solid, Assert.Single(Themes.CustomThemes).Style);
    }

    [Theory]
    [InlineData(WorkspaceThemeStyle.Flat, "is-flat", "plain background")]
    [InlineData(WorkspaceThemeStyle.Neon, "is-neon", "glowing accent light")]
    public async Task Flat_and_neon_styles_update_the_preview_and_save(WorkspaceThemeStyle value, string previewClass, string hint)
    {
        var cut = RenderLoaded();
        Button(cut, "New theme").Click();
        var style = cut.FindComponents<FluentRadioGroup<WorkspaceThemeStyle>>().Single(s => s.Instance.Label == "Surface style");

        await cut.InvokeAsync(() => style.Instance.ValueChanged.InvokeAsync(value));

        Assert.Contains(previewClass, cut.Find(".fw-theme-preview").ClassList);
        Assert.Contains(hint, cut.Find(".fw-theme-style-hint").TextContent);
        Assert.Equal(value, Themes.PreviewTheme?.Style);
        Button(cut, "Create theme").Click();
        Assert.Equal(value, Assert.Single(Themes.CustomThemes).Style);
    }

    [Fact]
    public void Duplicating_a_flat_preset_keeps_its_style()
    {
        var cut = RenderLoaded();

        Button(cut, "Duplicate Paper").Click();

        Assert.Contains("is-flat", cut.Find(".fw-theme-preview").ClassList);
        Assert.Equal(WorkspaceThemeStyle.Flat, Themes.PreviewTheme?.Style);
    }

    [Fact]
    public void Apply_activates_a_theme()
    {
        var cut = RenderLoaded();

        Button(cut, "Apply Ocean").Click();

        Assert.Equal("ocean", Themes.ActiveTheme.Id);
        Assert.True(HasButton(cut, "Ocean is applied"));
        Assert.Equal("ocean", Store.Data!.ActiveThemeId);
    }

    [Fact]
    public void Delete_requires_confirmation_and_falls_back_to_default()
    {
        string? deleted = null;
        Store.Data = new([Custom], Custom.Id);
        var cut = RenderLoaded(p => p.Add(x => x.OnThemeDeleted, id => deleted = id));

        Button(cut, $"Delete {Custom.Name}").Click();
        Assert.Equal($"Confirm deleting {Custom.Name}", cut.Find(".fw-theme-confirm[role=group]").GetAttribute("aria-label"));
        Button(cut, "Keep").Click();
        Assert.Empty(cut.FindAll(".fw-theme-confirm"));
        Assert.Single(Themes.CustomThemes);

        Button(cut, $"Delete {Custom.Name}").Click();
        Button(cut, $"Delete {Custom.Name} permanently").Click();

        Assert.Empty(Themes.CustomThemes);
        Assert.Equal("aurora", Themes.ActiveTheme.Id);
        Assert.Equal(Custom.Id, deleted);
        Assert.Contains("Theme deleted", cut.Markup);
    }

    [Fact]
    public void Custom_theme_limit_disables_creation()
    {
        Services.Configure<WorkspaceThemeOptions>(o => o.MaxCustomThemes = 1);
        Store.Data = new([Custom], "aurora");

        var cut = RenderLoaded();

        Assert.Contains("You have reached the limit of 1 custom themes.", cut.Markup);
        Assert.True(Button(cut, "New theme").HasAttribute("disabled"));
        Assert.True(Button(cut, "Duplicate Aurora").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Disposing_the_editor_clears_its_preview()
    {
        var cut = RenderLoaded();
        Button(cut, "Duplicate Ember").Click();
        Assert.NotNull(Themes.PreviewTheme);

        await DisposeComponentsAsync();

        Assert.Null(Themes.PreviewTheme);
    }
}
