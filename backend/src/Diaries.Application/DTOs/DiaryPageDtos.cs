namespace Diaries.Application.DTOs;

public sealed record CreateDiaryPageRequest(
    string? Title,
    string Content,
    DateOnly? EntryDate = null,
    int? MoodScore = null,
    string? MoodTag = null);

public sealed record UpdateDiaryPageRequest(
    string? Title,
    string Content,
    DateOnly EntryDate,
    int? MoodScore = null,
    string? MoodTag = null);

public sealed record DiaryPageResponse(
    Guid Id,
    Guid DiaryId,
    int PageNumber,
    string? Title,
    string Content,
    DateOnly EntryDate,
    int? MoodScore,
    string? MoodTag,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
