#if DEBUG
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Npgsql;

namespace Civix.Web.Installation;

internal static class DevelopmentSetup
{
    public static async Task ConfigureAsync(WebApplicationBuilder builder)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Civix", "Debug");
        Directory.CreateDirectory(root);
        var credentials = Path.Combine(root, "connection.protected");
        var token = Path.Combine(root, "setup-token.txt");
        var protector = DataProtectionProvider.Create("Civix.Debug").CreateProtector("PostgresConnection");
        if (!File.Exists(credentials))
        {
            Console.WriteLine("Primo avvio in debug. Verranno creati il ruolo e il database civix_debug su 127.0.0.1:5432.");
            var adminPassword = ReadPassword();
            if (string.IsNullOrEmpty(adminPassword))
                throw new InvalidOperationException("Avvia Civix in debug da un terminale e inserisci la password di postgres.");

            var db = await PostgresProvisioning.CreateAsync(5432, adminPassword, debug: true)
                ?? throw new InvalidOperationException("Ruolo o database civix_debug già presente. Ripristina la configurazione locale originale.");
            await File.WriteAllTextAsync(credentials, protector.Protect(db.ConnectionString));
        }

        var connection = new NpgsqlConnectionStringBuilder(protector.Unprotect(await File.ReadAllTextAsync(credentials)));
        if (connection is not { Host: "127.0.0.1", Port: 5432, Database: "civix_debug", Username: "civix_debug" })
            throw new InvalidOperationException("Connessione non valida per il debug locale.");

        if (!File.Exists(token))
            await File.WriteAllTextAsync(token, Convert.ToHexString(RandomNumberGenerator.GetBytes(24)));
        Console.WriteLine($"Debug locale · PostgreSQL civix_debug · file del codice di primo avvio: {token}");

        // Ignore service settings inherited from the shell, including unattended setup and restore.
        var config = builder.Configuration;
        config["ConnectionStrings:Civix"] = connection.ConnectionString;
        config["Civix:Storage"] = Path.Combine(root, "files");
        config["Civix:SecureCookies"] = "false";
        config["Setup:Token"] = (await File.ReadAllTextAsync(token)).Trim();
        foreach (var key in new[] { "Name", "Email", "Password", "Restore" })
            config[$"Setup:{key}"] = null;
        builder.Services.AddDataProtection().SetApplicationName("Civix.Debug");
        builder.Services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme,
            options => options.Cookie.Name = "Civix.Debug");
    }

    private static string? ReadPassword()
    {
        Console.Write("Password di postgres (input nascosto): ");
        if (Console.IsInputRedirected) return Console.ReadLine();

        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }
            if (key.Key == ConsoleKey.Backspace && password.Length > 0) password.Length--;
            else if (!char.IsControl(key.KeyChar)) password.Append(key.KeyChar);
        }
    }
}
#endif
