using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Diaries.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Diaries.API.Middleware;

// Middleware global que converte exceções de domínio e erros inesperados em ProblemDetails (RFC 7807) padronizados,
// impedindo vazamento de stack traces ou detalhes criptográficos em produção.
public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, errorCode, detail) = exception switch
        {
            ForbiddenDomainException f when f.Code == "invalid_credentials" =>
                (HttpStatusCode.Unauthorized, "Unauthorized", f.Code, f.Message),
            ForbiddenDomainException f =>
                (HttpStatusCode.Forbidden, "Forbidden", f.Code, f.Message),
            NotFoundDomainException nf =>
                (HttpStatusCode.NotFound, "Not Found", nf.Code, nf.Message),
            ConflictDomainException cf =>
                (HttpStatusCode.Conflict, "Conflict", cf.Code, cf.Message),
            DomainException dom =>
                (HttpStatusCode.BadRequest, "Validation Error", dom.Code, dom.Message),
            CryptographicException =>
                (HttpStatusCode.InternalServerError, "Security Error", "cryptography_error", "Failed to process encrypted data."),
            _ =>
                (HttpStatusCode.InternalServerError, "Internal Server Error", "internal_error",
                    environment.IsDevelopment() ? exception.Message : "An unexpected error occurred.")
        };

        if ((int)statusCode >= 500)
            logger.LogError(exception, "Unhandled error on {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogWarning("Domain error ({ErrorCode}) on {Method} {Path}: {Message}", errorCode, context.Request.Method, context.Request.Path, exception.Message);

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["errorCode"] = errorCode;
        problem.Extensions["traceId"] = context.TraceIdentifier;

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }
}
