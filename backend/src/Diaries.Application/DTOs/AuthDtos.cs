using Diaries.Domain.Enums;

namespace Diaries.Application.DTOs;

public sealed record RegisterRequest(
    string Email,
    string Password,
    string FullName,
    UserRole Role,
    string? ProfessionalLicense = null);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record UserProfileResponse(
    Guid Id,
    string Email,
    string FullName,
    UserRole Role,
    string? ProfessionalLicense,
    DateTime CreatedAtUtc);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    UserProfileResponse User);
