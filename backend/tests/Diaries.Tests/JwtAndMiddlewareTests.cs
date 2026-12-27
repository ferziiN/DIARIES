using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Diaries.API.Middleware;
using Diaries.Domain.Entities;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;
using Diaries.Infrastructure.Options;
using Diaries.Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Diaries.Tests;

// Testes do gerador JWT e do middleware global de exceções (ProblemDetails RFC 7807).
public sealed class JwtAndMiddlewareTests
{
    private sealed class FakeHostEnvironment(string envName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = envName;
        public string ApplicationName { get; set; } = "Diaries.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void JwtTokenService_ShouldEmitExpectedSubjectEmailAndRoleClaims()
    {
        var service = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Secret = "super-secret-jwt-signing-key-with-at-least-32-bytes",
            Issuer = "Diaries.API",
            Audience = "Diaries.Client",
            ExpirationMinutes = 60
        }));

        var user = User.Create("ana@example.com", "hashed", "Ana Silva", UserRole.Patient);
        var (token, expiresAt) = service.GenerateToken(user);

        Assert.True(expiresAt > DateTime.UtcNow.AddMinutes(55));

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("Diaries.API", parsed.Issuer);
        Assert.Equal(user.Id.ToString(), parsed.Subject);
        Assert.Equal("ana@example.com", parsed.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(UserRole.Patient.ToString(), parsed.Claims.First(c => c.Type == ClaimTypes.Role).Value);
    }

    [Theory]
    [InlineData("invalid_credentials", 401)]
    [InlineData("diary_access_denied", 403)]
    public async Task GlobalExceptionMiddleware_MapsForbiddenAndInvalidCredentialsProperly(string code, int expectedStatus)
    {
        var middleware = new GlobalExceptionMiddleware(
            next: _ => throw new ForbiddenDomainException("Access denied.", code),
            logger: NullLogger<GlobalExceptionMiddleware>.Instance,
            environment: new FakeHostEnvironment(Environments.Production));

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);

        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(code, json.RootElement.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task GlobalExceptionMiddleware_InProduction_HidesUnexpectedInternalErrorDetails()
    {
        var middleware = new GlobalExceptionMiddleware(
            next: _ => throw new InvalidOperationException("Sensitive internal SQL detail"),
            logger: NullLogger<GlobalExceptionMiddleware>.Instance,
            environment: new FakeHostEnvironment(Environments.Production));

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(500, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("Sensitive internal SQL detail", body);
    }
}
