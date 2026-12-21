using Microsoft.Extensions.Logging;

namespace Civix.Infrastructure.Operations;

// Mirror only structured operational events from the web container, never request bodies or secrets.
public sealed class ServiceLog(ILogger<ServiceLog> logger)
{
    private readonly Queue<string> entries = new();

    public void Write(string message)
    {
        logger.LogInformation("{Event}", message);
        lock (entries)
        {
            if (entries.Count == 50) entries.Dequeue();
            entries.Enqueue($"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC  {message}");
        }
    }

    public string[] Recent()
    {
        lock (entries) return entries.Reverse().ToArray();
    }
}
