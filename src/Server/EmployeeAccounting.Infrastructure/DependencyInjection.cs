using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Infrastructure.Persistence;
using EmployeeAccounting.Infrastructure.Reporting;
using EmployeeAccounting.Infrastructure.Repositories;
using EmployeeAccounting.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeAccounting.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string? seedDataDirectory = null,
        bool seedDemoEmployees = true)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorCodesToAdd: null);
            }));

        services.AddScoped<ILookupRepository, EfLookupRepository>();
        services.AddScoped<IEmployeeRepository, EfEmployeeRepository>();
        services.AddScoped<IDocumentTemplateRepository, EfDocumentTemplateRepository>();
        services.AddSingleton<IEmployeeReportGenerator, AsposeWordReportGenerator>();
        services.AddScoped<IDatabaseInitializer>(sp =>
            new EfDatabaseInitializer(
                sp.GetRequiredService<AppDbContext>(),
                seedDataDirectory,
                seedDemoEmployees));

        return services;
    }
}
