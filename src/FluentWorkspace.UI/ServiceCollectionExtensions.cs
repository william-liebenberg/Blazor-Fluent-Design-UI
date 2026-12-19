using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;
namespace FluentWorkspace.UI;
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFluentWorkspace(this IServiceCollection services)
    {
        services.AddFluentUIComponents();
        return services;
    }
}
