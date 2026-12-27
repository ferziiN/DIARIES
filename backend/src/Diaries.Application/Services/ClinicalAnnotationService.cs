using System.Text.Json;
using Diaries.Application.Abstractions;
using Diaries.Application.DTOs;
using Diaries.Domain.Entities;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;

namespace Diaries.Application.Services;

// Gerencia anotações clínicas criptografadas feitas por profissionais em cadernos destrancados e compartilhados.
public sealed class ClinicalAnnotationService(
    IDiaryRepository diaryRepository,
    ICareLinkRepository careLinkRepository,
    IClinicalAnnotationRepository annotationRepository,
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    IEncryptionService encryptionService,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork)
{
    public async Task<ClinicalAnnotationResponse> CreateAsync(
        Guid diaryId,
        CreateClinicalAnnotationRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureProfessionalRole();
        ValidateContent(request.Content);

        var diary = await EnsureProfessionalDiaryAccessAsync(diaryId, cancellationToken);

        if (request.DiaryPageId.HasValue)
        {
            var page = await diaryRepository.GetPageByIdAsync(diary.Id, request.DiaryPageId.Value, cancellationToken);
            if (page is null)
                throw new NotFoundDomainException("Referenced diary page does not exist in this diary.", "page_not_found");
        }

        var professional = await userRepository.GetByIdAsync(currentUserService.UserId, cancellationToken)
            ?? throw new NotFoundDomainException("Authenticated professional not found.", "user_not_found");

        var annotationId = Guid.NewGuid();
        var encrypted = encryptionService.Encrypt(request.Content, BuildAssociatedData(annotationId));

        var annotation = ClinicalAnnotation.Create(
            annotationId,
            diary.Id,
            request.DiaryPageId,
            professional.Id,
            request.IsVisibleToPatient,
            encrypted);

        await annotationRepository.AddAsync(annotation, cancellationToken);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: professional.Id,
                actorRole: UserRole.Professional,
                action: AuditAction.ClinicalAnnotationAdded,
                entityType: nameof(ClinicalAnnotation),
                entityId: annotation.Id,
                metadataJson: JsonSerializer.Serialize(new
                {
                    diaryId = diary.Id,
                    diaryPageId = request.DiaryPageId,
                    isVisibleToPatient = request.IsVisibleToPatient
                }),
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapResponse(annotation, professional.FullName, request.Content);
    }

    public async Task<IReadOnlyList<ClinicalAnnotationResponse>> ListByDiaryAsync(Guid diaryId, CancellationToken cancellationToken = default)
    {
        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        IReadOnlyList<ClinicalAnnotation> annotations;

        if (currentUserService.Role == UserRole.Patient)
        {
            diary.EnsureOwner(currentUserService.UserId);
            // Paciente visualiza exclusivamente orientações marcadas como visíveis (nunca notas clínicas privadas).
            annotations = await annotationRepository.ListForPatientAsync(diary.Id, cancellationToken);
        }
        else
        {
            var careLink = await careLinkRepository.GetActiveBetweenAsync(diary.OwnerId, currentUserService.UserId, cancellationToken);
            if (!diary.CanBeAccessedByProfessional(currentUserService.UserId, careLink is not null))
                throw new ForbiddenDomainException("This diary is locked or not shared with you.", "diary_access_denied");

            // Profissional visualiza apenas as próprias anotações (visíveis e privadas) sobre este caderno.
            annotations = await annotationRepository.ListForProfessionalAsync(diary.Id, currentUserService.UserId, cancellationToken);
        }

        return annotations
            .Select(a => MapResponse(
                a,
                a.Professional?.FullName ?? string.Empty,
                encryptionService.Decrypt(a.GetEncryptedPayload(), BuildAssociatedData(a.Id))))
            .ToList();
    }

    public async Task<ClinicalAnnotationResponse> UpdateAsync(
        Guid diaryId,
        Guid annotationId,
        UpdateClinicalAnnotationRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureProfessionalRole();
        ValidateContent(request.Content);

        var diary = await EnsureProfessionalDiaryAccessAsync(diaryId, cancellationToken);
        var annotation = await annotationRepository.GetByIdAsync(diary.Id, annotationId, cancellationToken)
            ?? throw new NotFoundDomainException("Clinical annotation not found.", "annotation_not_found");

        var encrypted = encryptionService.Encrypt(request.Content, BuildAssociatedData(annotation.Id));
        annotation.Update(currentUserService.UserId, request.IsVisibleToPatient, encrypted);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Professional,
                action: AuditAction.ClinicalAnnotationUpdated,
                entityType: nameof(ClinicalAnnotation),
                entityId: annotation.Id,
                metadataJson: JsonSerializer.Serialize(new { isVisibleToPatient = request.IsVisibleToPatient }),
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapResponse(annotation, annotation.Professional?.FullName ?? string.Empty, request.Content);
    }

    public async Task DeleteAsync(Guid diaryId, Guid annotationId, CancellationToken cancellationToken = default)
    {
        EnsureProfessionalRole();

        var diary = await EnsureProfessionalDiaryAccessAsync(diaryId, cancellationToken);
        var annotation = await annotationRepository.GetByIdAsync(diary.Id, annotationId, cancellationToken)
            ?? throw new NotFoundDomainException("Clinical annotation not found.", "annotation_not_found");

        if (annotation.ProfessionalId != currentUserService.UserId)
            throw new ForbiddenDomainException("Only the authoring professional can delete this annotation.", "not_annotation_author");

        annotationRepository.Remove(annotation);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                patientId: diary.OwnerId,
                actorUserId: currentUserService.UserId,
                actorRole: UserRole.Professional,
                action: AuditAction.ClinicalAnnotationDeleted,
                entityType: nameof(ClinicalAnnotation),
                entityId: annotation.Id,
                ipAddress: currentUserService.IpAddress),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Diary> EnsureProfessionalDiaryAccessAsync(Guid diaryId, CancellationToken cancellationToken)
    {
        var diary = await diaryRepository.GetByIdAsync(diaryId, includeShares: true, cancellationToken: cancellationToken)
            ?? throw new NotFoundDomainException("Diary not found.", "diary_not_found");

        var careLink = await careLinkRepository.GetActiveBetweenAsync(diary.OwnerId, currentUserService.UserId, cancellationToken);
        if (!diary.CanBeAccessedByProfessional(currentUserService.UserId, careLink is not null))
            throw new ForbiddenDomainException("This diary is locked or not shared with you.", "diary_access_denied");

        return diary;
    }

    private void EnsureProfessionalRole()
    {
        if (currentUserService.Role != UserRole.Professional)
            throw new ForbiddenDomainException("Only mental health professionals can author clinical annotations.", "professional_role_required");
    }

    private static void ValidateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new DomainException("Annotation content cannot be empty.", "empty_annotation_content");

        if (content.Length > 20_000)
            throw new DomainException("Annotation content exceeds the maximum limit of 20,000 characters.", "annotation_content_too_large");
    }

    public static string BuildAssociatedData(Guid annotationId) => $"clinical-annotation:{annotationId:N}";

    private static ClinicalAnnotationResponse MapResponse(ClinicalAnnotation annotation, string professionalName, string plaintext) =>
        new(
            annotation.Id,
            annotation.DiaryId,
            annotation.DiaryPageId,
            annotation.ProfessionalId,
            professionalName,
            annotation.IsVisibleToPatient,
            plaintext,
            annotation.CreatedAtUtc,
            annotation.UpdatedAtUtc);
}
