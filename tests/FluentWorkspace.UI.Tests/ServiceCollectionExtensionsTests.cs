using FluentWorkspace.UI.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace FluentWorkspace.UI.Tests;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddFluentWorkspace_registers_scoped_theme_service_with_browser_store()
    {
        var services = new ServiceCollection().AddSingleton<IJSRuntime, NullJSRuntime>();

        services.AddFluentWorkspace();

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        Assert.IsType<BrowserWorkspaceThemeStore>(scope.ServiceProvider.GetRequiredService<IWorkspaceThemeStore>());
        var service = scope.ServiceProvider.GetRequiredService<WorkspaceThemeService>();
        Assert.Same(service, scope.ServiceProvider.GetRequiredService<WorkspaceThemeService>());
        using var other = provider.CreateScope();
        Assert.NotSame(service, other.ServiceProvider.GetRequiredService<WorkspaceThemeService>());
    }

    [Fact]
    public void AddFluentWorkspace_applies_theme_options()
    {
        var brand = WorkspaceThemes.Ocean with { Id = "contoso", Name = "Contoso" };
        var services = new ServiceCollection();

        services.AddFluentWorkspace(themes =>
        {
            themes.Themes.Add(brand);
            themes.DefaultThemeId = "contoso";
            themes.StorageKey = "contoso-themes";
        });

        using var provider = services.AddSingleton<IJSRuntime, NullJSRuntime>().BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.Equal("contoso", scope.ServiceProvider.GetRequiredService<WorkspaceThemeService>().ActiveTheme.Id);
        Assert.Equal("contoso-themes", provider.GetRequiredService<IOptions<WorkspaceThemeOptions>>().Value.StorageKey);
    }

    [Fact]
    public void AddFluentWorkspace_keeps_a_store_registered_by_the_application()
    {
        var store = new InMemoryWorkspaceThemeStore();
        var services = new ServiceCollection().AddSingleton<IWorkspaceThemeStore>(store);

        services.AddFluentWorkspace();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.Same(store, scope.ServiceProvider.GetRequiredService<IWorkspaceThemeStore>());
    }

    [Fact]
    public void AddFluentWorkspace_registers_the_browser_cookie_reader()
    {
        using var provider = new ServiceCollection().AddSingleton<IJSRuntime, NullJSRuntime>().AddFluentWorkspace().BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        var reader = Assert.IsType<BrowserWorkspaceCookieReader>(scope.ServiceProvider.GetRequiredService<IWorkspaceCookieReader>());
        Assert.Null(reader.Read("fluent-workspace-theme")); // Not an in-process (WebAssembly) runtime.
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Host_cookie_reader_wins_whether_registered_before_or_after(bool before)
    {
        var host = new FixedCookieReader();
        var services = new ServiceCollection().AddSingleton<IJSRuntime, NullJSRuntime>();
        if (before) services.AddSingleton<IWorkspaceCookieReader>(host);

        services.AddFluentWorkspace();
        if (!before) services.AddSingleton<IWorkspaceCookieReader>(host);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.Same(host, scope.ServiceProvider.GetRequiredService<IWorkspaceCookieReader>());
    }

    private sealed class FixedCookieReader : IWorkspaceCookieReader
    {
        public string? Read(string name) => "1.1.aurora";
    }

    private sealed class NullJSRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => throw new NotSupportedException();
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => throw new NotSupportedException();
    }
}
