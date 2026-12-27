using System.Text;
using Civix.Application.Features.Registry;
using Civix.Domain.Entities;
using Xunit;

namespace Civix.Application.Tests;

public sealed class RegistryTests
{
    [Fact]
    public void FilesPreserveQuotedTextAndLeadingZerosAndDoNotEmitCsvFormulas()
    {
        var sheet = new Sheet(["Nome", "Telefono"], [["Èlia; \"A\"", "00123"]]);
        foreach (var parsed in new[] { RegistryFile.Read(RegistryFile.Csv(sheet), ".csv"),
            RegistryFile.Read(RegistryFile.Excel(sheet), ".xlsx") })
        {
            Assert.Equal(sheet.Headers, parsed.Headers);
            Assert.Equal(sheet.Rows[0], Assert.Single(parsed.Rows));
        }
        var csv = Encoding.UTF8.GetString(RegistryFile.Csv(new(["Nome"], [["=1+1"]])));
        Assert.Contains("'=1+1", csv);
        Assert.Throws<InvalidDataException>(() => RegistryFile.Read([1, 2, 3], ".xlsx"));
    }

    [Fact]
    public void MapAndPreviewRejectDuplicatesAndInvalidRowsBeforeAllocatingNumbers()
    {
        var settings = new RegistrySettings { Prefix = "ABC", Digits = 3 };
        var file = RegistryFile.Read(Encoding.UTF8.GetBytes(
            "Codice,Persona,Sede\nA,Ada,Nord\nB,ADA,Sud\nA,Carla,Sud\nC,,\nD,Bruno,\nE,Eva,"), ".csv");
        Assert.Throws<InvalidDataException>(() => ManageRegistry.Map(file, ["nome", "nome", ""], settings));
        var rows = ManageRegistry.Map(file, ["cf", "nome", ""], settings);
        var preview = RegistryRules.Preview(settings, rows, [("ABC001", "Bruno", "")]);
        Assert.Equal(["ABC002", "ABC003"], preview.Where(r => r.Error == null).Select(r => r.Values["matricola"]));
        Assert.Equal(4, preview.Count(r => r.Error != null));
    }

    [Theory]
    [InlineData(FieldKind.Number, "10,2", "abc")]
    [InlineData(FieldKind.Date, "2024-02-29", "2025-02-29")]
    [InlineData(FieldKind.Boolean, "Sì", "Forse")]
    [InlineData(FieldKind.Choice, "A", "A|B")]
    [InlineData(FieldKind.Multiple, "A|B", "A|Z")]
    [InlineData(FieldKind.Text, "Prova", " ")]
    public void CustomFieldsValidateTypedValues(FieldKind kind, string valid, string invalid)
    {
        var field = new RegistryField("field", "Sezione", "Campo", kind, true, Choices: ["A", "B"]);
        Assert.Equal(valid, field.Validate(valid));
        Assert.Throws<InvalidDataException>(() => field.Validate(invalid));
    }

    [Theory]
    [InlineData("iscrizione")]
    [InlineData("squadra")]
    [InlineData("operativo")]
    [InlineData("matricola")]
    [InlineData("telefono")]
    public void VolunteersCannotRequestRestrictedChanges(string key)
    {
        Assert.Throws<InvalidDataException>(() => RegistryRules.Propose(new(), [], new() { [key] = "2024-02-29" }, false));
    }
}
