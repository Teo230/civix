using Civix.Application.Features.Access;
using Civix.Application.Features.Associations.Commands;
using Civix.Application.Features.Registry;
using Civix.Infrastructure;
using Civix.Migrators.PostgreSQL;

namespace Civix.Web.Extensions;

internal static class ApplicationServiceExtensions
{
    public static IServiceCollection AddCivixServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Civix");
        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException("Set ConnectionStrings:Civix in configuration or User Secrets.");
        }

        services.AddInfrastructure(connection, PostgreSqlMigrations.AssemblyName);
        services.AddScoped<ConfigureAssociation>();
        services.AddScoped<ManageAccess>();
        services.AddScoped<ManageRegistry>();
        services.AddMemoryCache();
        services.AddHostedService<AccessStartup>();
        services.AddScoped<UpdateIdentity>();
        services.AddScoped<UpdateRoles>();
        services.AddScoped<RestoreConfiguration>();
        return services;
    }
}
