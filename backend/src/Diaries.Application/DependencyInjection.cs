using Diaries.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Diaries.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<CareLinkService>();
        services.AddScoped<DiaryService>();
        services.AddScoped<DiaryPageService>();
        services.AddScoped<ClinicalAnnotationService>();
        services.AddScoped<AuditLogService>();
        return services;
    }
}
