using FluentWorkspace.UI.Components;
using Microsoft.AspNetCore.Components;

namespace FluentWorkspace.UI.ComponentTests;

public class WorkspaceShellTests : WorkspaceTestContext
{
    // The shell reads RendererInfo to decide when entrance motion is safe; the demo runs Interactive Server.
    public WorkspaceShellTests() => SetRendererInfo(new RendererInfo("Server", isInteractive: true));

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
}
