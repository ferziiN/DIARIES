using Diaries.Application.Abstractions;
using Diaries.Application.DTOs;
using Diaries.Domain.Entities;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;

namespace Diaries.Application.Services;

// Serviço de autenticação e registro de usuários (Pacientes e Profissionais).
public sealed class AuthService(
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    IPasswordHashService passwordHashService,
    IJwtTokenService jwtTokenService,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork)
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 || request.Password.Length > 128)
            throw new DomainException("Password must be between 8 and 128 characters.", "invalid_password_length");

        var normalizedEmail = User.NormalizeEmail(request.Email);
        if (await userRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken))
            throw new ConflictDomainException("An account with this email already exists.", "email_already_registered");

        var passwordHash = passwordHashService.HashPassword(request.Password);
        var user = User.Create(normalizedEmail, passwordHash, request.FullName, request.Role, request.ProfessionalLicense);

        await userRepository.AddAsync(user, cancellationToken);

        // Registra o cadastro na trilha de auditoria quando o usuário é paciente (para histórico LGPD da conta).
        if (user.Role == UserRole.Patient)
        {
            await auditLogRepository.AddAsync(
                AuditLog.Create(
                    patientId: user.Id,
                    actorUserId: user.Id,
                    actorRole: user.Role,
                    action: AuditAction.UserRegistered,
                    entityType: nameof(User),
                    entityId: user.Id,
                    ipAddress: currentUserService.IpAddress),
                cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var (accessToken, expiresAtUtc) = jwtTokenService.GenerateToken(user);
        return new AuthResponse(accessToken, expiresAtUtc, MapProfile(user));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = User.NormalizeEmail(request.Email);
        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        // Mensagem genérica proposital para não revelar se o e-mail existe na base (mitigação de enumeração de contas).
        if (user is null || !user.IsActive || !passwordHashService.VerifyPassword(user.PasswordHash, request.Password ?? string.Empty))
            throw new ForbiddenDomainException("Invalid email or password.", "invalid_credentials");

        if (user.Role == UserRole.Patient)
        {
            await auditLogRepository.AddAsync(
                AuditLog.Create(
                    patientId: user.Id,
                    actorUserId: user.Id,
                    actorRole: user.Role,
                    action: AuditAction.UserLoggedIn,
                    entityType: nameof(User),
                    entityId: user.Id,
                    ipAddress: currentUserService.IpAddress),
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var (accessToken, expiresAtUtc) = jwtTokenService.GenerateToken(user);
        return new AuthResponse(accessToken, expiresAtUtc, MapProfile(user));
    }

    public async Task<UserProfileResponse> GetCurrentProfileAsync(CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(currentUserService.UserId, cancellationToken)
            ?? throw new NotFoundDomainException("Authenticated user not found.", "user_not_found");

        return MapProfile(user);
    }

    private static UserProfileResponse MapProfile(User user) =>
        new(user.Id, user.Email, user.FullName, user.Role, user.ProfessionalLicense, user.CreatedAtUtc);
}
