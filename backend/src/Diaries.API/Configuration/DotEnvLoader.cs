using Npgsql;

namespace Diaries.API.Configuration;

// Carrega variáveis do arquivo .env da raiz do monorepo em desenvolvimento local,
// sem sobrescrever variáveis já injetadas pelo ambiente (Docker Compose, Render ou VPS).
public static class DotEnvLoader
{
    public static void LoadIfPresent()
    {
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            var envFile = Path.Combine(current.FullName, ".env");
            if (File.Exists(envFile))
            {
                ApplyFile(envFile);
                return;
            }

            current = current.Parent;
        }
    }

    private static void ApplyFile(string filePath)
    {
        foreach (var rawLine in File.ReadAllLines(filePath))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
                continue;

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim();

            if (value.Length >= 2 &&
                ((value.StartsWith('"') && value.EndsWith('"')) || (value.StartsWith('\'') && value.EndsWith('\''))))
            {
                value = value[1..^1];
            }

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                Environment.SetEnvironmentVariable(key, value);
        }
    }

    // Resolve a string de conexão PostgreSQL a partir de ConnectionStrings:DefaultConnection, DATABASE_URL (Render/Aiven) ou POSTGRES_*.
    public static string ResolveConnectionString(IConfiguration configuration)
    {
        var explicitConn = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(explicitConn))
            return explicitConn;

        var databaseUrl = configuration["DATABASE_URL"];
        if (!string.IsNullOrWhiteSpace(databaseUrl))
            return ConvertDatabaseUrlToNpgsql(databaseUrl);

        var host = configuration["POSTGRES_HOST"] ?? "localhost";
        var port = int.TryParse(configuration["POSTGRES_PORT"], out var parsedPort) ? parsedPort : 5432;
        var database = configuration["POSTGRES_DB"] ?? "diaries_dev";
        var username = configuration["POSTGRES_USER"] ?? "diaries_user";
        var password = configuration["POSTGRES_PASSWORD"] ?? string.Empty;

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = port,
            Database = database,
            Username = username,
            Password = password
        };

        return builder.ConnectionString;
    }

    private static string ConvertDatabaseUrlToNpgsql(string databaseUrl)
    {
        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = SslMode.Require
        };

        return builder.ConnectionString;
    }
}
