namespace Diaries.Application.DTOs;

public sealed record CreateClinicalAnnotationRequest(
    Guid? DiaryPageId,
    string Content,
    bool IsVisibleToPatient);

public sealed record UpdateClinicalAnnotationRequest(
    string Content,
    bool IsVisibleToPatient);

public sealed record ClinicalAnnotationResponse(
    Guid Id,
    Guid DiaryId,
    Guid? DiaryPageId,
    Guid ProfessionalId,
    string ProfessionalName,
    bool IsVisibleToPatient,
    string Content,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
