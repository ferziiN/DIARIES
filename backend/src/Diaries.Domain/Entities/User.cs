using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;

namespace Diaries.Domain.Entities;

// Entidade de usuário da plataforma (Paciente ou Profissional de Saúde Mental).
public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public string? ProfessionalLicense { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    // Construtor protegido exigido pelo Entity Framework Core na materialização.
    private User() { }

    public static User Create(
        string email,
        string passwordHash,
        string fullName,
        UserRole role,
        string? professionalLicense = null)
    {
        var normalizedEmail = NormalizeEmail(email);

        if (string.IsNullOrWhiteSpace(normalizedEmail) || !normalizedEmail.Contains('@'))
            throw new DomainException("A valid email address is required.", "invalid_email");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Password hash is required.", "invalid_password");

        var trimmedName = fullName?.Trim() ?? string.Empty;
        if (trimmedName.Length < 2 || trimmedName.Length > 150)
            throw new DomainException("Full name must be between 2 and 150 characters.", "invalid_full_name");

        if (!Enum.IsDefined(role))
            throw new DomainException("Invalid user role.", "invalid_role");

        // Registro profissional (ex.: CRP/CRM) só faz sentido para profissionais de saúde mental.
        var normalizedLicense = role == UserRole.Professional && !string.IsNullOrWhiteSpace(professionalLicense)
            ? professionalLicense.Trim()
            : null;

        var now = DateTime.UtcNow;

        return new User
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            PasswordHash = passwordHash,
            FullName = trimmedName,
            Role = role,
            ProfessionalLicense = normalizedLicense,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public static string NormalizeEmail(string email) =>
        (email ?? string.Empty).Trim().ToLowerInvariant();
}
