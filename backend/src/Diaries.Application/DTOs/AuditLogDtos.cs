using Diaries.Domain.Enums;

namespace Diaries.Application.DTOs;

public sealed record AuditLogResponse(
    Guid Id,
    Guid ActorUserId,
    UserRole ActorRole,
    AuditAction Action,
    string EntityType,
    Guid EntityId,
    string? MetadataJson,
    string? IpAddress,
    DateTime CreatedAtUtc);

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
