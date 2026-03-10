using Microsoft.JSInterop;
using ShadcnBlazor.Components.Dialog.Services;
using ShadcnBlazor.Components.Popover.Models;
using ShadcnBlazor.Components.Popover.Services;
using ShadcnBlazor.Components.Shared.Services;
using ShadcnBlazor.Components.Shared.Services.Interop;
using ShadcnBlazor.Components.Sheet.Services;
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
        
        // shadcn frontend services
        services.Configure<PopoverOptions>(_ => { });
        services.AddScoped<IPopoverRegistry, PopoverRegistry>();
        services.AddScoped<IPopoverService, PopoverService>();

        services.AddScoped<IDialogService, DialogService>();
        services.AddScoped<IDialogJsService, DialogJsService>();
        services.AddScoped<ScrollLockService>();

        services.AddScoped(sp => new PopoverInterop(
            sp.GetRequiredService<IJSRuntime>(),
            PopoverInterop.DefaultModulePaths));

        services.AddScoped(sp => new FocusScopeInterop(
            sp.GetRequiredService<IJSRuntime>(),
            FocusScopeInterop.DefaultModulePaths));
        services.AddScoped<IFocusScopeService, FocusScopeService>();

        services.AddScoped(sp => new KeyInterceptorInterop(
            sp.GetRequiredService<IJSRuntime>(),
            KeyInterceptorInterop.DefaultModulePaths));
        services.AddScoped<IKeyInterceptorService, KeyInterceptorService>();

        services.AddScoped(sp => new ScrollLockInterop(
            sp.GetRequiredService<IJSRuntime>(),
            ScrollLockInterop.DefaultModulePaths));

        services.AddScoped(sp => new DialogInterop(
            sp.GetRequiredService<IJSRuntime>(),
            DialogInterop.DefaultModulePaths));

        services.AddScoped(sp => new SheetInterop(
            sp.GetRequiredService<IJSRuntime>(),
            SheetInterop.DefaultModulePaths));
        services.AddScoped<ISheetJsService, SheetJsService>();
        services.AddScoped<ISheetService, SheetService>();

        
        return services;
    }
}