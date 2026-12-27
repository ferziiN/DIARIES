using System.Text;
using System.Text.Json.Serialization;
using Diaries.API.Configuration;
using Diaries.API.Middleware;
using Diaries.API.Security;
using Diaries.Application;
using Diaries.Application.Abstractions;
using Diaries.Infrastructure;
using Diaries.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

// Carrega o .env da raiz em ambiente local antes de construir o WebApplicationBuilder.
DotEnvLoader.LoadIfPresent();

var builder = WebApplication.CreateBuilder(args);

// Garante leitura das variáveis de ambiente recém-carregadas do .env.
builder.Configuration.AddEnvironmentVariables();

var connectionString = DotEnvLoader.ResolveConnectionString(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, HttpCurrentUserService>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, connectionString);

// Serializa enums como texto legível (ex.: "Patient", "Active", "DiaryUnlocked") para facilitar o consumo pelo Vue 3.
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();

// Configuração de autenticação JWT Bearer com validação estrita de assinatura, emissor, audiência e expiração.
var jwtSecret = builder.Configuration["JWT_SECRET"]
                ?? builder.Configuration["Jwt:Secret"]
                ?? throw new InvalidOperationException("JWT_SECRET is not configured.");
var jwtIssuer = builder.Configuration["JWT_ISSUER"] ?? builder.Configuration["Jwt:Issuer"] ?? "Diaries.API";
var jwtAudience = builder.Configuration["JWT_AUDIENCE"] ?? builder.Configuration["Jwt:Audience"] ?? "Diaries.Client";

if (Encoding.UTF8.GetByteCount(jwtSecret) < 32)
    throw new InvalidOperationException("JWT_SECRET must be at least 32 bytes long.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

// CORS configurável por variável de ambiente para suportar Vite local (5173), Capacitor e produção.
var allowedOrigins = (builder.Configuration["CORS_ALLOWED_ORIGINS"] ?? "http://localhost:5173,capacitor://localhost,http://localhost")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy("DiariesCors", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// Valida imediatamente na inicialização (fail-fast) se a chave AES-256-GCM e o serviço JWT estão válidos.
_ = app.Services.GetRequiredService<IEncryptionService>();
_ = app.Services.GetRequiredService<IJwtTokenService>();

// Permite aplicar migrations automaticamente quando AUTO_MIGRATE=true (útil em Docker Compose e deploy inicial no Render).
if (string.Equals(app.Configuration["AUTO_MIGRATE"], "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<DiariesDbContext>();
    await db.Database.MigrateAsync();
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "DIARIES API — Phase 1";
    });
}

app.UseCors("DiariesCors");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Exposto para testes de integração com WebApplicationFactory no projeto Diaries.Tests.
public partial class Program;
