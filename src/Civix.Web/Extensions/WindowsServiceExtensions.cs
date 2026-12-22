using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Logging.EventLog;

namespace Civix.Web.Extensions;

internal static class WindowsServiceExtensions
{
    public static void ConfigureWindowsService(this WebApplicationBuilder builder)
    {
        if (!OperatingSystem.IsWindows() || !WindowsServiceHelpers.IsWindowsService())
        {
            return;
        }

        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Civix");
        builder.Configuration.AddJsonFile(Path.Combine(data, "service.json"), optional: false, reloadOnChange: false);
        builder.Services.AddWindowsService(options => options.ServiceName = "Civix");
        builder.Services.Configure<EventLogSettings>(options =>
        {
            if (OperatingSystem.IsWindows())
            {
                options.SourceName = "Civix";
            }
        });
        builder.Services.AddDataProtection()
            .SetApplicationName("Civix")
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(data, "keys")))
            .ProtectKeysWithDpapi(protectToLocalMachine: true);
    }
}
