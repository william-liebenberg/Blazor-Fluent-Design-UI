using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.FluentUI.AspNetCore.Components;
namespace FluentWorkspace.UI;
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFluentWorkspace(this IServiceCollection services) => services.AddFluentWorkspace(null);

    /// <summary>
    /// Registers Fluent UI and workspace theming. Register your own scoped <see cref="IWorkspaceThemeStore"/> to replace browser storage, and an
    /// <see cref="IWorkspaceCookieReader"/> that reads request cookies when the host prerenders on the server.
    /// </summary>
    public static IServiceCollection AddFluentWorkspace(this IServiceCollection services, Action<WorkspaceThemeOptions>? configureThemes)
    {
        services.AddFluentUIComponents();
        var options = services.AddOptions<WorkspaceThemeOptions>();
        if (configureThemes is not null) options.Configure(configureThemes);
        services.TryAddScoped<IWorkspaceThemeStore, BrowserWorkspaceThemeStore>();
        services.TryAddScoped<IWorkspaceCookieReader, BrowserWorkspaceCookieReader>();
        services.TryAddScoped<WorkspaceThemeService>();
        return services;
    }
}
