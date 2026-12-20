using System.Text;
using Npgsql;

namespace Civix.Web.Installation;

// Neither credential belongs in command-line arguments.
internal static class PostgresProvisioning
{
    public static async Task<int> RunAsync(string port)
    {
        if (!Console.IsInputRedirected || !Console.IsOutputRedirected ||
            !ushort.TryParse(port, out var number) || number == 0)
            return 1;

        Console.InputEncoding = Encoding.UTF8;
        var password = await Console.In.ReadToEndAsync();
        if (string.IsNullOrEmpty(password)) return 1;

        try
        {
            var app = await CreateAsync(number, password, debug: false);
            if (app is null) return 2;
            Console.Write(app.ConnectionString);
            return 0;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.InvalidPassword)
        {
            return 3;
        }
        catch (PostgresException ex)
        {
            Console.Error.WriteLine($"PostgreSQL SQLSTATE {ex.SqlState}");
            return 4;
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException)
        {
            return 5;
        }
    }

    internal static async Task<NpgsqlConnectionStringBuilder?> CreateAsync(ushort port, string password, bool debug)
    {
        // Only fixed identifiers chosen here may be interpolated into the DDL.
        var name = debug ? "civix_debug" : "civix";
        var admin = new NpgsqlConnectionStringBuilder
        {
            Host = "127.0.0.1", Port = port, Database = "postgres", Username = "postgres",
            Password = password, Pooling = false, Timeout = 10, SearchPath = "pg_catalog"
        };
        await using var db = new NpgsqlConnection(admin.ConnectionString);
        await db.OpenAsync();
        await using var check = new NpgsqlCommand("""
            SELECT EXISTS (SELECT FROM pg_roles WHERE rolname = @name)
                OR EXISTS (SELECT FROM pg_database WHERE datname = @name)
            """, db);
        check.Parameters.AddWithValue("name", name);
        if (await check.ExecuteScalarAsync() is true) return null;

        // Generate the secret inside PostgreSQL so it never appears in client SQL or command logs.
        await using var createRole = new NpgsqlCommand($"""
            CREATE FUNCTION pg_temp.create_civix_role() RETURNS text LANGUAGE plpgsql AS $$
            DECLARE
                secret text := gen_random_uuid()::text || gen_random_uuid()::text;
            BEGIN
                EXECUTE format('CREATE ROLE {name} LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD %L', secret);
                RETURN secret;
            END
            $$;
            SELECT pg_temp.create_civix_role()
            """, db);
        var secret = (string)(await createRole.ExecuteScalarAsync())!;

        // CREATE DATABASE must run outside a transaction. Only undo our own newly created role.
        try
        {
            await using var createDatabase = new NpgsqlCommand($"CREATE DATABASE {name} OWNER {name}", db);
            await createDatabase.ExecuteNonQueryAsync();
        }
        catch (PostgresException)
        {
            await using var rollback = new NpgsqlCommand($"DROP ROLE {name}", db);
            await rollback.ExecuteNonQueryAsync();
            throw;
        }

        return new NpgsqlConnectionStringBuilder
        {
            Host = admin.Host, Port = port, Database = name, Username = name, Password = secret
        };
    }
}
