namespace Diaries.Application.DTOs;

public sealed record CreateDiaryRequest(
    string Title,
    string? Description = null,
    string? ColorHex = null);

public sealed record UpdateDiaryRequest(
    string Title,
    string? Description = null,
    string? ColorHex = null);

public sealed record ShareDiaryRequest(Guid ProfessionalId);

public sealed record DiaryShareResponse(
    Guid Id,
    Guid ProfessionalId,
    string ProfessionalName,
    string ProfessionalEmail,
    DateTime GrantedAtUtc,
    DateTime? RevokedAtUtc,
    bool IsActive);

public sealed record DiarySummaryResponse(
    Guid Id,
    Guid OwnerId,
    string Title,
    string? Description,
    string? ColorHex,
    bool IsLocked,
    bool IsArchived,
    int PageCount,
    int ActiveShareCount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record DiaryDetailResponse(
    Guid Id,
    Guid OwnerId,
    string OwnerName,
    string Title,
    string? Description,
    string? ColorHex,
    bool IsLocked,
    bool IsArchived,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<DiaryShareResponse> ActiveShares);

public sealed record SharedDiaryResponse(
    Guid Id,
    Guid OwnerId,
    string PatientName,
    string Title,
    string? Description,
    string? ColorHex,
    int PageCount,
    DateTime UpdatedAtUtc);
