using System.Security.Cryptography;
using Civix.Application.Features.Associations;
using Civix.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.WindowsServices;

namespace Civix.Infrastructure.Persistence;

public sealed class AttachmentStore(IConfiguration configuration, IHostEnvironment environment)
{
    private readonly string root = configuration["Civix:Storage"] ?? DefaultStorage(environment);
    internal string AuditDirectory => Path.Combine(root, "audit");

    private static string DefaultStorage(IHostEnvironment environment)
    {
        if (WindowsServiceHelpers.IsWindowsService())
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Civix", "files");
        if (environment.IsDevelopment())
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Civix", "Debug", "files");
        return Path.Combine(AppContext.BaseDirectory, "files");
    }

    private string Location(Guid id) => Path.Combine(root, id.ToString("N"));

    public void Probe()
    {
        Directory.CreateDirectory(root);
        using var probe = new FileStream(Location(Guid.NewGuid()), FileMode.CreateNew, FileAccess.Write,
            FileShare.None, 1, FileOptions.DeleteOnClose);
        probe.WriteByte(1);
    }

    public async Task<Attachment> WriteAsync(string name, byte[] png)
    {
        if (png.Length is < 24 or > Branding.ImageLimit || !png.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            throw new InvalidDataException();

        var file = new Attachment
        {
            Name = name, ContentType = "image/png", Size = png.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(png))
        };
        Directory.CreateDirectory(root);
        await File.WriteAllBytesAsync(Location(file.Id), png);
        return file;
    }

    public async Task<byte[]> ReadAsync(Attachment file)
    {
        var bytes = await File.ReadAllBytesAsync(Location(file.Id));
        if (bytes.LongLength != file.Size || Convert.ToHexString(SHA256.HashData(bytes)) != file.Sha256)
            throw new InvalidDataException();
        return bytes;
    }

    public void Delete(Guid id) => File.Delete(Location(id));
}
