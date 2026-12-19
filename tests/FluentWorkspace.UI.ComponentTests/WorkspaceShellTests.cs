using Bunit.TestDoubles;
using FluentWorkspace.UI.Components;
using FluentWorkspace.UI.Testing;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace FluentWorkspace.UI.ComponentTests;

public class WorkspaceShellTests : WorkspaceTestContext
{
    // The shell reads RendererInfo to decide when entrance motion is safe; the demo runs Interactive Server.
    public WorkspaceShellTests()
    {
        Services.AddSingleton<IWorkspaceCookieReader>(Cookies);
        PersistentState = AddBunitPersistentComponentState();
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    // Stands in for the host's cookie reader (WebAssembly's document.cookie or the server request); empty unless a test adds cookies.
    private FakeCookieReader Cookies { get; } = new();

    // Stands in for state handed from prerendering to the interactive render.
    private BunitPersistentComponentState PersistentState { get; }

    private IRenderedComponent<WorkspaceShell> RenderShell(Action<ComponentParameterCollectionBuilder<WorkspaceShell>>? parameters = null)
    {
        var cut = Render<WorkspaceShell>(p =>
        {
            p.Add(x => x.Brand, "Contoso");
            p.Add(x => x.Links, [new WorkspaceLink("Overview", "/", "⌂"), new WorkspaceLink("Themes", "themes")]);
            p.AddChildContent("<p id=\"page\">Page content</p>");
            parameters?.Invoke(p);
        });
        cut.WaitForAssertion(() => Assert.True(Themes.IsLoaded));
        return cut;
    }

    private static string ThemeCss(IRenderedComponent<WorkspaceShell> cut) => cut.Find("style").TextContent;

    [Fact]
    public void Renders_shell_landmarks_links_and_content()
    {
        var cut = RenderShell();

        Assert.Equal("Main navigation", cut.Find("nav").GetAttribute("aria-label"));
        Assert.Equal(["Overview", "Themes"], cut.FindAll("nav a").Select(a => a.GetAttribute("aria-label")));
        Assert.Contains("Contoso", cut.Find(".brand").TextContent);
        Assert.Equal("Page content", cut.Find("main #page").TextContent);
    }

    [Fact]
    public void Applies_active_theme_tokens_with_zero_specificity_scope()
    {
        var cut = RenderShell();
        var workspace = cut.Find(".workspace");
        var scope = workspace.ClassList.Single(c => c.StartsWith("fw-ts-", StringComparison.Ordinal));

        Assert.Equal("aurora", workspace.GetAttribute("data-fw-theme"));
        Assert.Contains("light", workspace.ClassList);
        Assert.StartsWith($":where(.workspace.{scope}){{", ThemeCss(cut));
        Assert.Contains($"--fw-accent:{WorkspaceThemes.Aurora.Light!.Accent};", ThemeCss(cut));
        Assert.Contains($":where(html:has(.workspace.{scope})){{color-scheme:light;scrollbar-color:", ThemeCss(cut));
    }

    [Theory]
    [InlineData("midnight", "dark")]
    [InlineData("daylight", "light")]
    public void Single_mode_theme_forces_its_mode_and_hides_the_toggle(string themeId, string mode)
    {
        Store.Data = new([], themeId);

        var cut = RenderShell();

        cut.WaitForAssertion(() => Assert.Equal(themeId, cut.Find(".workspace").GetAttribute("data-fw-theme")));
        Assert.Contains(mode, cut.Find(".workspace").ClassList);
        Assert.False(HasButton(cut, "Switch to dark mode"));
        Assert.False(HasButton(cut, "Switch to light mode"));
    }

    [Fact]
    public void Toggle_switches_between_light_and_dark_palettes()
    {
        var cut = RenderShell();

        Button(cut, "Switch to dark mode").Click();

        Assert.Contains("dark", cut.Find(".workspace").ClassList);
        Assert.Contains($"--fw-accent:{WorkspaceThemes.Aurora.Dark!.Accent};", ThemeCss(cut));
        Assert.Contains("color-scheme:dark;", ThemeCss(cut));
        Assert.True(HasButton(cut, "Switch to light mode"));
    }

    [Fact]
    public async Task Rerenders_when_the_theme_or_preview_changes()
    {
        var cut = RenderShell();

        await cut.InvokeAsync(() => Themes.SetActiveThemeAsync("ember"));
        cut.WaitForAssertion(() => Assert.Equal("ember", cut.Find(".workspace").GetAttribute("data-fw-theme")));

        await cut.InvokeAsync(() => Themes.SetPreview(WorkspaceThemes.Midnight));
        cut.WaitForAssertion(() => Assert.Equal("midnight", cut.Find(".workspace").GetAttribute("data-fw-theme")));
        Assert.Contains("dark", cut.Find(".workspace").ClassList);

        await cut.InvokeAsync(() => Themes.SetPreview(null));
        cut.WaitForAssertion(() => Assert.Equal("ember", cut.Find(".workspace").GetAttribute("data-fw-theme")));
    }

    [Fact]
    public async Task Themes_without_glass_render_solid_surfaces()
    {
        var solid = InMemoryWorkspaceThemeStore.CustomTheme() with { Glass = false };
        Store.Data = new([solid], solid.Id);

        var cut = RenderShell();

        cut.WaitForAssertion(() => Assert.Contains("fw-solid", cut.Find(".workspace").ClassList));
        Assert.Contains("--fw-surface-solid:#", ThemeCss(cut));

        await cut.InvokeAsync(() => Themes.SetActiveThemeAsync("aurora"));
        cut.WaitForAssertion(() => Assert.DoesNotContain("fw-solid", cut.Find(".workspace").ClassList));
    }

    [Theory]
    [InlineData(WorkspaceThemeStyle.Glass, new string[0], new[] { "fw-solid", "fw-flat", "fw-neon" })]
    [InlineData(WorkspaceThemeStyle.Solid, new[] { "fw-solid" }, new[] { "fw-flat", "fw-neon" })]
    [InlineData(WorkspaceThemeStyle.Flat, new[] { "fw-solid", "fw-flat" }, new[] { "fw-neon" })]
    [InlineData(WorkspaceThemeStyle.Neon, new[] { "fw-solid", "fw-neon" }, new[] { "fw-flat" })]
    public void Theme_style_sets_the_surface_classes(WorkspaceThemeStyle style, string[] present, string[] absent)
    {
        var theme = InMemoryWorkspaceThemeStore.CustomTheme() with { Style = style };
        Store.Data = new([theme], theme.Id);

        var cut = RenderShell();

        cut.WaitForAssertion(() => Assert.Equal(theme.Id, cut.Find(".workspace").GetAttribute("data-fw-theme")));
        var classes = cut.Find(".workspace").ClassList;
        Assert.All(present, c => Assert.Contains(c, classes));
        Assert.All(absent, c => Assert.DoesNotContain(c, classes));
    }

    [Fact]
    public async Task Previewing_a_flat_or_neon_preset_switches_surface_classes()
    {
        var cut = RenderShell();

        await cut.InvokeAsync(() => Themes.SetPreview(WorkspaceThemes.Paper));
        cut.WaitForAssertion(() => Assert.Contains("fw-flat", cut.Find(".workspace").ClassList));

        await cut.InvokeAsync(() => Themes.SetPreview(WorkspaceThemes.Synthwave));
        cut.WaitForAssertion(() => Assert.Contains("fw-neon", cut.Find(".workspace").ClassList));
        Assert.DoesNotContain("fw-flat", cut.Find(".workspace").ClassList);
    }

    [Fact]
    public void Renders_topbar_content_before_the_theme_toggle()
    {
        var cut = RenderShell(p => p.Add(x => x.TopbarContent, "<span id=\"extra\">Extra</span>"));

        var actions = cut.Find(".topbar-actions");
        Assert.Equal("extra", actions.FirstElementChild?.Id);
        Assert.Equal("Switch to dark mode", actions.LastElementChild?.GetAttribute("aria-label"));
    }

    [Fact]
    public void Each_shell_instance_uses_its_own_theme_scope()
    {
        var first = RenderShell();
        var second = RenderShell();

        static string Scope(IRenderedComponent<WorkspaceShell> cut) => cut.Find(".workspace").ClassList.Single(c => c.StartsWith("fw-ts-", StringComparison.Ordinal));
        Assert.NotEqual(Scope(first), Scope(second));
    }

    private BunitJSModuleInterop SetupController(bool? storedDark, bool browserResponds = true)
    {
        var controller = JSInterop.SetupModule("./_content/FluentWorkspace.UI/workspace.js").SetupModule("attach", _ => true);
        var getDark = controller.Setup<bool?>("getDark", _ => true);
        if (browserResponds) getDark.SetResult(storedDark); // Otherwise the browser state never arrives.
        foreach (var identifier in new[] { "beginThemeChange", "endThemeChange", "remember", "setDark" }) controller.SetupVoid(identifier, _ => true).SetVoidResult();
        return controller;
    }

    private static int Calls(BunitJSModuleInterop controller, string identifier) => controller.Invocations.Count(i => i.Identifier == identifier);

    private static IEnumerable<string?> Remembered(BunitJSModuleInterop controller) =>
        controller.Invocations.Where(i => i.Identifier == "remember").Select(i => i.Arguments[0] as string);

    [Theory]
    [InlineData("1.1.ember", "ember", "dark")]
    [InlineData("0.0.ocean", "ocean", "light")]
    [InlineData("0.1.custom-0123456789ab", "aurora", "dark")] // Custom themes resolve after loading; meanwhile the default theme renders in the remembered mode.
    [InlineData("not-a-preference", "aurora", "light")]
    public void First_render_uses_the_preference_carried_over_from_prerendering(string remembered, string themeId, string mode)
    {
        PersistentState.Persist("fw-shell:fluent-workspace-theme", remembered);
        SetupController(storedDark: null, browserResponds: false);

        var cut = Render<WorkspaceShell>();

        var workspace = cut.Find(".workspace");
        Assert.Equal(themeId, workspace.GetAttribute("data-fw-theme"));
        Assert.Contains(mode, workspace.ClassList);
        Assert.Contains($"color-scheme:{mode};", ThemeCss(cut));
    }

    [Fact]
    public void First_render_uses_the_cookie_reader_when_nothing_was_prerendered()
    {
        Cookies.Values["contoso-shell"] = "1.1.ember";
        SetupController(storedDark: null, browserResponds: false);

        var cut = Render<WorkspaceShell>(p => p.Add(x => x.StorageKey, "contoso-shell"));

        var workspace = cut.Find(".workspace");
        Assert.Equal("ember", workspace.GetAttribute("data-fw-theme"));
        Assert.Contains("dark", workspace.ClassList);
        Assert.Equal(["contoso-shell"], Cookies.Requested);
    }

    [Fact]
    public void Prerendered_preference_takes_precedence_over_the_cookie_reader()
    {
        Cookies.Values["fluent-workspace-theme"] = "1.1.ember";
        PersistentState.Persist("fw-shell:fluent-workspace-theme", "0.0.ocean");
        SetupController(storedDark: null, browserResponds: false);

        var cut = Render<WorkspaceShell>();

        Assert.Equal("ocean", cut.Find(".workspace").GetAttribute("data-fw-theme"));
        Assert.Empty(Cookies.Requested);
    }

    [Fact]
    public void Cookie_preference_is_handed_to_the_interactive_render()
    {
        Cookies.Values["fluent-workspace-theme"] = "1.0.ocean";
        SetupController(storedDark: null, browserResponds: false);
        Render<WorkspaceShell>();

        PersistentState.TriggerOnPersisting();

        Assert.True(PersistentState.TryTake<string>("fw-shell:fluent-workspace-theme", out var persisted));
        Assert.Equal("1.0.ocean", persisted);
    }

    private sealed class FakeCookieReader : IWorkspaceCookieReader
    {
        public Dictionary<string, string> Values { get; } = [];
        public List<string> Requested { get; } = [];

        public string? Read(string name)
        {
            Requested.Add(name);
            return Values.GetValueOrDefault(name);
        }
    }

    [Fact]
    public void Restored_mode_is_kept_when_the_browser_has_no_stored_mode()
    {
        PersistentState.Persist("fw-shell:fluent-workspace-theme", "1.1.aurora");
        var controller = SetupController(storedDark: null);

        var cut = RenderShell();

        cut.WaitForAssertion(() => Assert.Equal(["1.1.aurora"], Remembered(controller)));
        Assert.Contains("dark", cut.Find(".workspace").ClassList);
        Assert.Equal(0, Calls(controller, "beginThemeChange"));
    }

    [Fact]
    public void Remembers_the_preference_and_cross_fades_mode_changes()
    {
        var controller = SetupController(storedDark: false);
        var cut = RenderShell();

        cut.WaitForAssertion(() => Assert.Equal(["0.0.aurora"], Remembered(controller)));
        Assert.Equal(0, Calls(controller, "beginThemeChange")); // Nothing changed after loading, so no cross-fade.

        Button(cut, "Switch to dark mode").Click();

        cut.WaitForAssertion(() => Assert.Equal(["0.0.aurora", "1.1.aurora"], Remembered(controller)));
        Assert.Contains("dark", cut.Find(".workspace").ClassList);
        Assert.Equal(1, Calls(controller, "beginThemeChange"));
        Assert.Equal(1, Calls(controller, "endThemeChange"));
        controller.VerifyInvoke("setDark");
    }

    [Fact]
    public void Cross_fades_when_loading_changes_what_the_first_render_showed()
    {
        Store.Data = new([], "ember");
        var controller = SetupController(storedDark: true);

        var cut = RenderShell();

        cut.WaitForAssertion(() => Assert.Equal(["1.1.ember"], Remembered(controller)));
        Assert.Contains("dark", cut.Find(".workspace").ClassList);
        Assert.Equal(1, Calls(controller, "beginThemeChange"));
        Assert.Equal(1, Calls(controller, "endThemeChange"));
    }

    [Fact]
    public async Task Switching_themes_cross_fades_but_editing_a_theme_applies_instantly()
    {
        var controller = SetupController(storedDark: false);
        var cut = RenderShell();
        var draft = Themes.CreateDraft();

        await cut.InvokeAsync(() => Themes.SetPreview(draft));
        cut.WaitForAssertion(() => Assert.Equal(1, Calls(controller, "endThemeChange")));
        await cut.InvokeAsync(() => Themes.SetPreview(draft with { Radius = 6 }));

        cut.WaitForAssertion(() => Assert.Contains("--fw-radius:6px;", ThemeCss(cut)));
        Assert.Equal(1, Calls(controller, "beginThemeChange"));
        Assert.Equal(["0.0.aurora"], Remembered(controller)); // Previews are not remembered.
    }
}
