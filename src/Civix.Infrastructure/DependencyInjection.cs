using Civix.Application.Common.Interfaces;
using Civix.Application.Features.Access;
using Civix.Application.Features.Associations;
using Civix.Application.Features.Diagnostics;
using Civix.Application.Features.Registry;
using Civix.Domain.Entities;
using Civix.Infrastructure.Identity;
using Civix.Infrastructure.Installation;
using Civix.Infrastructure.Operations;
using Civix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Civix.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connection,
        string migrationsAssembly)
    {
        services.AddDbContextFactory<CivixDb>(o => o.UseNpgsql(connection, pg => pg.MigrationsAssembly(migrationsAssembly)));
        services.AddScoped<IPasswordHasher<Account>, PasswordHasher<Account>>();
        services.AddScoped<IAccessStore, AccessStore>();
        services.AddScoped<IRegistryStore, RegistryStore>();
        services.AddSingleton<ICardWriter, CardWriter>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAssociationStore, AssociationStore>();
        services.AddScoped<IAssociationQueries, AssociationQueries>();
        services.AddScoped<IServiceDiagnostics, ServiceDiagnostics>();
        services.AddSingleton<AttachmentStore>();
        services.AddSingleton<ServiceLog>();
        services.AddSingleton<SetupAudit>();
        services.AddSingleton<ISetupAudit>(sp => sp.GetRequiredService<SetupAudit>());
        services.AddHostedService<DatabaseInitialization>();
        services.AddHostedService<Scheduler>();
        return services;
    }
}
