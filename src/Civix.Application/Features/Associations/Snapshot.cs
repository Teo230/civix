using System.Text.Json;
using Civix.Domain.Entities;

namespace Civix.Application.Features.Associations;

public sealed record Snapshot(int Version, Branding Brand, string[] Roles, Schedule Schedule)
{
    public const int Limit = 3 * 1024 * 1024;

    public void Validate()
    {
        Brand.Validate();
        Role.ValidateSet(Roles);
        Schedule.Validate();
    }

    public static Snapshot Read(byte[] data)
    {
        try
        {
            if (data.Length <= Limit && JsonSerializer.Deserialize<Snapshot>(data) is
                { Version: 1, Brand: not null, Roles: not null, Schedule.Name: Schedule.FileCheck } snapshot)
                return snapshot;
        }
        catch (JsonException) { }
        throw new InvalidDataException();
    }

    public static Snapshot New(Branding brand) =>
        new(1, brand, [Role.Admin, "Coordinatore", "Consigliere", "Contabile", "Caposquadra", "Volontario"], new Schedule());
}
