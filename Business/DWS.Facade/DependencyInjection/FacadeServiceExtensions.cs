// Purpose: Registers business services for use by the application.
using DWS.Facade.Interfaces;
using DWS.Facade.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DWS.Facade.DependencyInjection;

/// <summary>
/// Registers application business services with dependency injection.
/// </summary>
public static class FacadeServiceExtensions
{
    // Registers all business services used by the web app and API.
    public static IServiceCollection AddFacadeServices(
        this IServiceCollection services)
    {
        services.AddScoped<IBrandFacade, BrandFacade>();
        services.AddScoped<IWarrantyVerificationFacade, WarrantyVerificationFacade>();

        return services;
    }
}
