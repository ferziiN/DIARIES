using Diaries.Domain.Entities;
using Diaries.Domain.Enums;
using Diaries.Domain.ValueObjects;

namespace Diaries.Application.Abstractions;

// Contratos de criptografia, autenticação, auditoria e repositórios mantêm a camada de aplicação independente do banco e de bibliotecas externas.
public interface IEncryptionService
{
    EncryptedPayload Encrypt(string plaintext, string associatedData);
    string Decrypt(EncryptedPayload payload, string associatedData);
}

public interface IPasswordHashService
{
    string HashPassword(string plainPassword);
    bool VerifyPassword(string passwordHash, string plainPassword);
}

public interface IJwtTokenService
{
    (string AccessToken, DateTime ExpiresAtUtc) GenerateToken(User user);
}

public interface ICurrentUserService
{
    bool IsAuthenticated { get; }
    Guid UserId { get; }
    UserRole Role { get; }
    string Email { get; }
    string? IpAddress { get; }
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
}

public interface ICareLinkRepository
{
    Task<CareLink?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CareLink?> GetActiveOrPendingBetweenAsync(Guid patientId, Guid professionalId, CancellationToken cancellationToken = default);
    Task<CareLink?> GetActiveBetweenAsync(Guid patientId, Guid professionalId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CareLink>> ListByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(CareLink careLink, CancellationToken cancellationToken = default);
}

public interface IDiaryRepository
{
    Task<Diary?> GetByIdAsync(Guid id, bool includeShares = false, bool includePages = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Diary>> ListByOwnerIdAsync(Guid ownerId, bool includeArchived = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Diary>> ListSharedWithProfessionalAsync(Guid professionalId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DiaryShare>> ListActiveSharesByCareLinkAsync(Guid careLinkId, CancellationToken cancellationToken = default);
    Task<int> GetNextPageNumberAsync(Guid diaryId, CancellationToken cancellationToken = default);
    Task<DiaryPage?> GetPageByIdAsync(Guid diaryId, Guid pageId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DiaryPage>> ListPagesByDiaryIdAsync(Guid diaryId, CancellationToken cancellationToken = default);
    Task AddDiaryAsync(Diary diary, CancellationToken cancellationToken = default);
    Task AddShareAsync(DiaryShare share, CancellationToken cancellationToken = default);
    Task AddPageAsync(DiaryPage page, CancellationToken cancellationToken = default);
    void RemovePage(DiaryPage page);
}

public interface IClinicalAnnotationRepository
{
    Task<ClinicalAnnotation?> GetByIdAsync(Guid diaryId, Guid annotationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClinicalAnnotation>> ListForPatientAsync(Guid diaryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClinicalAnnotation>> ListForProfessionalAsync(Guid diaryId, Guid professionalId, CancellationToken cancellationToken = default);
    Task AddAsync(ClinicalAnnotation annotation, CancellationToken cancellationToken = default);
    void Remove(ClinicalAnnotation annotation);
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> ListByPatientIdAsync(
        Guid patientId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
