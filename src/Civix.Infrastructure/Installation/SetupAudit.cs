using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Civix.Application.Common.Interfaces;
using Civix.Infrastructure.Operations;
using Civix.Infrastructure.Persistence;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.WindowsServices;

namespace Civix.Infrastructure.Installation;

// Keep the one-time code out of the web log, Event Log and exports.
public sealed class SetupAudit(AttachmentStore files, ServiceLog log) : ISetupAudit
{
    private readonly string path = Path.Combine(files.AuditDirectory, "setup.log");
    private string? token;

    public void Initialize(bool configured, IHostEnvironment environment)
    {
        var record = File.Exists(path) ? File.ReadAllText(path) : "";
        var pending = Regex.Match(record, @"token=([A-F0-9]{64})\s*\z");
        if (configured)
        {
            if (pending.Success) Complete();
            return;
        }

        if (pending.Success)
            token = pending.Groups[1].Value;
        else
        {
            token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            Write($"{DateTimeOffset.UtcNow:O} setup.pending token={token}");
        }
        log.Write($"Codice di primo avvio nel registro di audit locale {path}");
        // Write directly to the developer console, bypassing all logging providers.
        if (environment.IsDevelopment() && !WindowsServiceHelpers.IsWindowsService())
            Console.WriteLine($"Codice di primo avvio Civix: {token}");
    }

    public bool Accepts(string value) =>
        token is { } expected && value.Length == expected.Length &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(value));

    public void Complete()
    {
        token = null;
        // The committed association also blocks replay if the process stops before redaction.
        try
        {
            var redacted = Regex.Replace(File.Exists(path) ? File.ReadAllText(path) : "", @"token=[A-F0-9]{64}", "token=[redacted]");
            Write($"{redacted.TrimEnd()}{Environment.NewLine}{DateTimeOffset.UtcNow:O} setup.completed");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Setup already committed. Retry redaction on the next service start.
            log.Write($"Codice già invalidato. Verifica i permessi del registro di audit {path}");
        }
    }

    private void Write(string record)
    {
        if (OperatingSystem.IsWindows())
            Directory.CreateDirectory(files.AuditDirectory);
        else
            Directory.CreateDirectory(files.AuditDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        var temporary = Path.Combine(files.AuditDirectory, Path.GetRandomFileName());
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        try
        {
            using (var writer = new StreamWriter(temporary, Encoding.UTF8, options))
                writer.WriteLine(record);
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }
}
