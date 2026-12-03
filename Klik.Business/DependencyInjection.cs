using Klik.Business.Services;
using Klik.Entities.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Klik.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services)
    {
        services.AddScoped<IClinicService, ClinicService>();

        return services;
    }
}
