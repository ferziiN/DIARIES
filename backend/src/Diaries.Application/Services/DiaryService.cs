using System.Text.Json;
using Diaries.Application.Abstractions;
using Diaries.Application.DTOs;
using Diaries.Domain.Entities;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;

namespace Diaries.Application.Services;

// Orquestra criação, gerenciamento, destrancamento/trancamento (Locker) e compartilhamento explícito de cadernos.
public sealed class DiaryService(
    IDiaryRepository diaryRepository,
    ICareLinkRepository careLinkRepository,
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork)
{
    public async Task<DiaryDetailResponse> CreateAsync(CreateDiaryRequest request, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();

        var owner = await userRepository.GetByIdAsync(currentUserService.UserId, cancellationToken)
            ?? throw new NotFoundDomainException("Authenticated user not found.", "user_not_found");

        var diary = Diary.Create(owner.Id, request.Title, request.Description, request.ColorHex);
        await diaryRepository.AddDiaryAsync(diary, cancellationToken);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: owner.Id,
                actorUserId: owner.Id,
                actorRole: UserRole.Patient,
                action: AuditAction.DiaryCreated,
                entityType: nameof(Diary),
                entityId: diary.Id,
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapDetail(diary, owner.FullName, []);
    }

    public async Task<IReadOnlyList<DiarySummaryResponse>> ListMineAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();

        var diaries = await diaryRepository.ListByOwnerIdAsync(currentUserService.UserId, includeArchived, cancellationToken);
        return diaries
            .Select(d => new DiarySummaryResponse(
                d.Id,
                d.OwnerId,
                d.Title,
                d.Description,
                d.ColorHex,
                d.IsLocked,
                d.IsArchived,
                d.Pages.Count,
                d.Shares.Count(s => s.IsActive),
                d.CreatedAtUtc,
                d.UpdatedAtUtc))
            .ToList();
    }

    public async Task<IReadOnlyList<SharedDiaryResponse>> ListSharedWithMeAsync(CancellationToken cancellationToken = default)
    {
        if (currentUserService.Role != UserRole.Professional)
            throw new ForbiddenDomainException("Only mental health professionals can list shared diaries.", "professional_role_required");

        var diaries = await diaryRepository.ListSharedWithProfessionalAsync(currentUserService.UserId, cancellationToken);
        return diaries
            .Select(d => new SharedDiaryResponse(
                d.Id,
                d.OwnerId,
                d.Owner?.FullName ?? string.Empty,
                d.Title,
                d.Description,
                d.ColorHex,
                d.Pages.Count,
                d.UpdatedAtUtc))
            .ToList();
    }

    public async Task<DiaryDetailResponse> GetByIdAsync(Guid diaryId, CancellationToken cancellationToken = default)
    {
        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        if (currentUserService.Role == UserRole.Patient)
        {
            diary.EnsureOwner(currentUserService.UserId);
            return MapDetail(diary, diary.Owner?.FullName ?? string.Empty, diary.Shares.Where(s => s.IsActive));
        }

        // Profissional: valida todas as condições do Locker e grava evento de visualização na auditoria do paciente.
        var careLink = await careLinkRepository.GetActiveBetweenAsync(diary.OwnerId, currentUserService.UserId, cancellationToken);
        if (!diary.CanBeAccessedByProfessional(currentUserService.UserId, careLink is not null))
            throw new ForbiddenDomainException("This diary is locked or not shared with you.", "diary_access_denied");

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Professional,
                action: AuditAction.DiaryViewedByProfessional,
                entityType: nameof(Diary),
                entityId: diary.Id,
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Profissional não precisa enxergar lista de outros profissionais compartilhados no mesmo caderno.
        var ownShare = diary.Shares.Where(s => s.IsActive && s.ProfessionalId == currentUserService.UserId);
        return MapDetail(diary, diary.Owner?.FullName ?? string.Empty, ownShare);
    }

    public async Task<DiaryDetailResponse> UpdateAsync(Guid diaryId, UpdateDiaryRequest request, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();

        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        diary.UpdateDetails(currentUserService.UserId, request.Title, request.Description, request.ColorHex);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapDetail(diary, diary.Owner?.FullName ?? string.Empty, diary.Shares.Where(s => s.IsActive));
    }

    public async Task ArchiveAsync(Guid diaryId, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();

        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        diary.Archive(currentUserService.UserId);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Patient,
                action: AuditAction.DiaryLocked,
                entityType: nameof(Diary),
                entityId: diary.Id,
                metadataJson: JsonSerializer.Serialize(new { archived = true }),
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<DiaryDetailResponse> UnlockAsync(Guid diaryId, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();

        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        diary.Unlock(currentUserService.UserId);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Patient,
                action: AuditAction.DiaryUnlocked,
                entityType: nameof(Diary),
                entityId: diary.Id,
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapDetail(diary, diary.Owner?.FullName ?? string.Empty, diary.Shares.Where(s => s.IsActive));
    }

    public async Task<DiaryDetailResponse> LockAsync(Guid diaryId, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();

        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        diary.Lock(currentUserService.UserId);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Patient,
                action: AuditAction.DiaryLocked,
                entityType: nameof(Diary),
                entityId: diary.Id,
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapDetail(diary, diary.Owner?.FullName ?? string.Empty, diary.Shares.Where(s => s.IsActive));
    }

    public async Task<DiaryShareResponse> ShareAsync(Guid diaryId, ShareDiaryRequest request, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();

        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        var careLink = await careLinkRepository.GetActiveBetweenAsync(currentUserService.UserId, request.ProfessionalId, cancellationToken)
            ?? throw new ForbiddenDomainException("An active care link with this professional is required before sharing.", "active_care_link_required");

        var professional = await userRepository.GetByIdAsync(request.ProfessionalId, cancellationToken)
            ?? throw new NotFoundDomainException("Professional not found.", "professional_not_found");

        var share = diary.ShareWith(currentUserService.UserId, careLink);
        await diaryRepository.AddShareAsync(share, cancellationToken);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Patient,
                action: AuditAction.DiaryShared,
                entityType: nameof(DiaryShare),
                entityId: share.Id,
                metadataJson: JsonSerializer.Serialize(new { diaryId = diary.Id, professionalId = professional.Id }),
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new DiaryShareResponse(
            share.Id,
            professional.Id,
            professional.FullName,
            professional.Email,
            share.GrantedAtUtc,
            share.RevokedAtUtc,
            share.IsActive);
    }

    public async Task RevokeShareAsync(Guid diaryId, Guid professionalId, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();

        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        diary.RevokeShare(currentUserService.UserId, professionalId);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Patient,
                action: AuditAction.DiaryShareRevoked,
                entityType: nameof(Diary),
                entityId: diary.Id,
                metadataJson: JsonSerializer.Serialize(new { professionalId }),
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void EnsurePatientRole()
    {
        if (currentUserService.Role != UserRole.Patient)
            throw new ForbiddenDomainException("Only patients can manage their own diaries.", "patient_role_required");
    }

    private static DiaryDetailResponse MapDetail(Diary diary, string ownerName, IEnumerable<DiaryShare> shares) =>
        new(
            diary.Id,
            diary.OwnerId,
            ownerName,
            diary.Title,
            diary.Description,
            diary.ColorHex,
            diary.IsLocked,
            diary.IsArchived,
            diary.CreatedAtUtc,
            diary.UpdatedAtUtc,
            shares.Select(s => new DiaryShareResponse(
                s.Id,
                s.ProfessionalId,
                s.Professional?.FullName ?? string.Empty,
                s.Professional?.Email ?? string.Empty,
                s.GrantedAtUtc,
                s.RevokedAtUtc,
                s.IsActive)).ToList());
}
