namespace Civix.Application.Common.Interfaces;

public interface ISetupAudit
{
    bool Accepts(string value);
    void Complete();
}
