using Diaries.Application.Abstractions;
using Diaries.Application.DTOs;
using Diaries.Domain.Entities;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;

namespace Diaries.Application.Services;

// Gerencia páginas dos cadernos com criptografia AES-256-GCM transparente na camada de aplicação.
public sealed class DiaryPageService(
    IDiaryRepository diaryRepository,
    ICareLinkRepository careLinkRepository,
    IAuditLogRepository auditLogRepository,
    IEncryptionService encryptionService,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork)
{
    public async Task<DiaryPageResponse> CreateAsync(Guid diaryId, CreateDiaryPageRequest request, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();
        ValidateContent(request.Content);

        var diary = await diaryRepository.GetByIdAsync(diaryId, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        diary.EnsureOwner(currentUserService.UserId);
        if (diary.IsArchived)
            throw new DomainException("Cannot add pages to an archived diary.", "diary_archived");

        var pageId = Guid.NewGuid();
        var nextPageNumber = await diaryRepository.GetNextPageNumberAsync(diary.Id, cancellationToken);
        var entryDate = request.EntryDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        // O Associated Data vincula o texto cifrado ao ID exato da página, impedindo troca de linhas no banco de dados.
        var encrypted = encryptionService.Encrypt(request.Content, BuildAssociatedData(pageId));
        var page = DiaryPage.Create(pageId, diary.Id, nextPageNumber, request.Title, entryDate, request.MoodScore, request.MoodTag, encrypted);

        await diaryRepository.AddPageAsync(page, cancellationToken);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Patient,
                action: AuditAction.DiaryPageCreated,
                entityType: nameof(DiaryPage),
                entityId: page.Id,
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapResponse(page, request.Content);
    }

    public async Task<IReadOnlyList<DiaryPageResponse>> ListByDiaryAsync(Guid diaryId, CancellationToken cancellationToken = default)
    {
        var diary = await LoadAndAuthorizeDiaryReadAsync(diaryId, cancellationToken);
        var pages = await diaryRepository.ListPagesByDiaryIdAsync(diary.Id, cancellationToken);

        if (currentUserService.Role == UserRole.Professional)
        {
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
        }

        return pages
            .Select(p => MapResponse(p, encryptionService.Decrypt(p.GetEncryptedPayload(), BuildAssociatedData(p.Id))))
            .ToList();
    }

    public async Task<DiaryPageResponse> GetByIdAsync(Guid diaryId, Guid pageId, CancellationToken cancellationToken = default)
    {
        var diary = await LoadAndAuthorizeDiaryReadAsync(diaryId, cancellationToken);
        var page = await diaryRepository.GetPageByIdAsync(diary.Id, pageId, cancellationToken)
            ?? throw new NotFoundDomainException("Diary page not found.", "page_not_found");

        if (currentUserService.Role == UserRole.Professional)
        {
            await auditLogRepository.AddAsync(
                AuditLog.Create(
                    patientId: diary.OwnerId,
                    actorUserId: currentUserService.UserId,
                    actorRole: UserRole.Professional,
                    action: AuditAction.DiaryViewedByProfessional,
                    entityType: nameof(DiaryPage),
                    entityId: page.Id,
                    ipAddress: currentUserService.IpAddress),
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var plaintext = encryptionService.Decrypt(page.GetEncryptedPayload(), BuildAssociatedData(page.Id));
        return MapResponse(page, plaintext);
    }

    public async Task<DiaryPageResponse> UpdateAsync(Guid diaryId, Guid pageId, UpdateDiaryPageRequest request, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();
        ValidateContent(request.Content);

        var diary = await diaryRepository.GetByIdAsync(diaryId, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        diary.EnsureOwner(currentUserService.UserId);
        if (diary.IsArchived)
            throw new DomainException("Cannot edit pages in an archived diary.", "diary_archived");

        var page = await diaryRepository.GetPageByIdAsync(diary.Id, pageId, cancellationToken)
            ?? throw new NotFoundDomainException("Diary page not found.", "page_not_found");

        // Cada atualização gera um novo nonce aleatório AES-GCM, nunca reutilizando o par (chave, nonce).
        var encrypted = encryptionService.Encrypt(request.Content, BuildAssociatedData(page.Id));
        page.Update(request.Title, request.EntryDate, request.MoodScore, request.MoodTag, encrypted);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Patient,
                action: AuditAction.DiaryPageUpdated,
                entityType: nameof(DiaryPage),
                entityId: page.Id,
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapResponse(page, request.Content);
    }

    public async Task DeleteAsync(Guid diaryId, Guid pageId, CancellationToken cancellationToken = default)
    {
        EnsurePatientRole();

        var diary = await diaryRepository.GetByIdAsync(diaryId, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        diary.EnsureOwner(currentUserService.UserId);

        var page = await diaryRepository.GetPageByIdAsync(diary.Id, pageId, cancellationToken)
            ?? throw new NotFoundDomainException("Diary page not found.", "page_not_found");

        diaryRepository.RemovePage(page);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Patient,
                action: AuditAction.DiaryPageDeleted,
                entityType: nameof(DiaryPage),
                entityId: page.Id,
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Diary> LoadAndAuthorizeDiaryReadAsync(Guid diaryId, CancellationToken cancellationToken)
    {
        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        if (currentUserService.Role == UserRole.Patient)
        {
            diary.EnsureOwner(currentUserService.UserId);
            return diary;
        }

        var careLink = await careLinkRepository.GetActiveBetweenAsync(diary.OwnerId, currentUserService.UserId, cancellationToken);
        if (!diary.CanBeAccessedByProfessional(currentUserService.UserId, careLink is not null))
            throw new ForbiddenDomainException("This diary is locked or not shared with you.", "diary_access_denied");

        return diary;
    }

    private void EnsurePatientRole()
    {
        if (currentUserService.Role != UserRole.Patient)
            throw new ForbiddenDomainException("Only patients can write or modify diary pages.", "patient_role_required");
    }

    private static void ValidateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new DomainException("Page content cannot be empty.", "empty_page_content");

        if (content.Length > 50_000)
            throw new DomainException("Page content exceeds the maximum limit of 50,000 characters.", "page_content_too_large");
    }

    public static string BuildAssociatedData(Guid pageId) => $"diary-page:{pageId:N}";

    private static DiaryPageResponse MapResponse(DiaryPage page, string plaintext) =>
        new(
            page.Id,
            page.DiaryId,
            page.PageNumber,
            page.Title,
            plaintext,
            page.EntryDate,
            page.MoodScore,
            page.MoodTag,
            page.CreatedAtUtc,
            page.UpdatedAtUtc);
}
