using System.Security.Claims;
using Diaries.Application.Abstractions;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;

namespace Diaries.API.Security;

// Extrai identidade, perfil (Patient/Professional) e endereço IP do HttpContext autenticado via JWT.
public sealed class HttpCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public bool IsAuthenticated =>
        httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    public Guid UserId
    {
        get
        {
            var raw = httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? httpContextAccessor.HttpContext?.User?.FindFirstValue("sub");

            if (!Guid.TryParse(raw, out var id))
                throw new ForbiddenDomainException("Authenticated user identifier is missing.", "unauthenticated");

            return id;
        }
    }

    public UserRole Role
    {
        get
        {
            var raw = httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Role);
            if (!Enum.TryParse<UserRole>(raw, ignoreCase: true, out var role))
                throw new ForbiddenDomainException("Authenticated user role is missing.", "missing_role");

            return role;
        }
    }

    public string Email =>
        httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Email)
        ?? httpContextAccessor.HttpContext?.User?.FindFirstValue("email")
        ?? string.Empty;

    public string? IpAddress
    {
        get
        {
            var context = httpContextAccessor.HttpContext;
            if (context is null)
                return null;

            // Respeita X-Forwarded-For quando rodando atrás de proxy reverso (Render / Nginx na VPS).
            var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(forwarded))
                return forwarded.Split(',')[0].Trim();

            return context.Connection.RemoteIpAddress?.ToString();
        }
    }
}
