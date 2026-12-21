using Civix.Domain.Entities;

namespace Civix.Application.Features.Diagnostics;

public sealed record ServiceStatusReport(bool Connected, bool Writable, Schedule? Schedule, string[] Entries);

public interface IServiceDiagnostics
{
    Task<ServiceStatusReport> ReadAsync();
}
