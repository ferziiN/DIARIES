using Diaries.Application.Abstractions;
using Diaries.Infrastructure.Options;
using Diaries.Infrastructure.Persistence;
using Diaries.Infrastructure.Persistence.Repositories;
using Diaries.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Diaries.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, string connectionString)
    {
        services.Configure<EncryptionOptions>(options =>
        {
            options.MasterKey = configuration["ENCRYPTION_MASTER_KEY"]
                                ?? configuration[$"{EncryptionOptions.SectionName}:MasterKey"]
                                ?? string.Empty;

            if (int.TryParse(configuration["ENCRYPTION_KEY_VERSION"] ?? configuration[$"{EncryptionOptions.SectionName}:KeyVersion"], out var version))
                options.KeyVersion = version;
        });

        services.Configure<JwtOptions>(options =>
        {
            options.Secret = configuration["JWT_SECRET"]
                             ?? configuration[$"{JwtOptions.SectionName}:Secret"]
                             ?? string.Empty;
            options.Issuer = configuration["JWT_ISSUER"]
                             ?? configuration[$"{JwtOptions.SectionName}:Issuer"]
                             ?? "Diaries.API";
            options.Audience = configuration["JWT_AUDIENCE"]
                               ?? configuration[$"{JwtOptions.SectionName}:Audience"]
                               ?? "Diaries.Client";

            if (int.TryParse(configuration["JWT_EXPIRATION_MINUTES"] ?? configuration[$"{JwtOptions.SectionName}:ExpirationMinutes"], out var exp))
                options.ExpirationMinutes = exp;
        });

        services.AddDbContext<DiariesDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(DiariesDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
            }));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DiariesDbContext>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICareLinkRepository, CareLinkRepository>();
        services.AddScoped<IDiaryRepository, DiaryRepository>();
        services.AddScoped<IClinicalAnnotationRepository, ClinicalAnnotationRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        // Singleton pois a chave mestra e as credenciais de assinatura são imutáveis em tempo de execução.
        services.AddSingleton<IEncryptionService, AesGcmEncryptionService>();
        services.AddSingleton<IPasswordHashService, PasswordHashService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        return services;
    }
}
