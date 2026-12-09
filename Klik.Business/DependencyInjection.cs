using Klik.Business.Services;
using Klik.Entities.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Klik.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services)
    {
        services.AddScoped<IClinicService, ClinicService>();
        services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
        services.AddScoped<ISpecialtyService, SpecialtyService>();
        services.AddScoped<IVetService, VetService>();
        services.AddScoped<IPetService, PetService>();
        services.AddScoped<IVaccinationService, VaccinationService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
