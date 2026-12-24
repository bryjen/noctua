using ShadcnBlazor.Components.Popover.Models;
using ShadcnBlazor.Components.Shared.Configuration;
using ShadcnBlazor.Components.Sonner.Services;
using SmartFinances.Web.Components.ErrorHandling;
using SmartFinances.Web.Services.PageState;
using TailwindMerge.Extensions;

namespace SmartFinances.Web.Configuration.Builder;

/// <summary>
/// Configures services related to the frontend/user-facing UI.
/// </summary>
public static class FrontendConfiguration
{
    public static IServiceCollection ConfigureFrontend(this IServiceCollection services)
    {
        services.AddOptions();

        services.AddTailwindMerge();

        // Auto-register all shadcn frontend services
        services.ConfigureShadcnBlazorServices();
        services.Remove(new ServiceDescriptor(typeof(SonnerService), typeof(SonnerService), ServiceLifetime.Scoped));
        services.AddScoped<NoctuaSonnerService>();
        services.AddScoped<TransactionStateService>();

        // App-specific configuration
        services.Configure<PopoverOptions>(_ => { });

        return services;
    }
}