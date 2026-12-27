using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace Diaries.Infrastructure.Persistence;

// Factory usada pelo CLI `dotnet ef migrations` em tempo de design para gerar e aplicar migrations
// lendo automaticamente o arquivo .env da raiz do projeto quando as variáveis não estiverem no shell.
public sealed class DiariesDbContextDesignTimeFactory : IDesignTimeDbContextFactory<DiariesDbContext>
{
    public DiariesDbContext CreateDbContext(string[] args)
    {
        LoadDotEnvIfPresent();

        var explicitConn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        string connectionString;

        if (!string.IsNullOrWhiteSpace(explicitConn))
        {
            connectionString = explicitConn;
        }
        else
        {
            var host = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost";
            var port = int.TryParse(Environment.GetEnvironmentVariable("POSTGRES_PORT"), out var parsedPort) ? parsedPort : 5432;
            var db = Environment.GetEnvironmentVariable("POSTGRES_DB") ?? "diaries_dev";
            var user = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "diaries_user";
            var pass = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? string.Empty;

            connectionString = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = port,
                Database = db,
                Username = user,
                Password = pass
            }.ConnectionString;
        }

        var optionsBuilder = new DbContextOptionsBuilder<DiariesDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsAssembly(typeof(DiariesDbContext).Assembly.FullName));

        return new DiariesDbContext(optionsBuilder.Options);
    }

    private static void LoadDotEnvIfPresent()
    {
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            var envFile = Path.Combine(current.FullName, ".env");
            if (File.Exists(envFile))
            {
                foreach (var rawLine in File.ReadAllLines(envFile))
                {
                    var line = rawLine.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                        continue;

                    var idx = line.IndexOf('=');
                    if (idx <= 0)
                        continue;

                    var key = line[..idx].Trim();
                    var val = line[(idx + 1)..].Trim().Trim('"', '\'');
                    if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                        Environment.SetEnvironmentVariable(key, val);
                }
                return;
            }

            current = current.Parent;
        }
    }
}
