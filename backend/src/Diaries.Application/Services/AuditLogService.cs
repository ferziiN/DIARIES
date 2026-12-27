using Diaries.Application.Abstractions;
using Diaries.Application.DTOs;
using Diaries.Domain.Enums;
using Diaries.Domain.Exceptions;

namespace Diaries.Application.Services;

// Permite ao paciente consultar sua própria trilha de auditoria (LGPD).
public sealed class AuditLogService(
    IAuditLogRepository auditLogRepository,
    ICurrentUserService currentUserService)
{
    public async Task<PagedResponse<AuditLogResponse>> ListMineAsync(int page = 1, int pageSize = 25, CancellationToken cancellationToken = default)
    {
        if (currentUserService.Role != UserRole.Patient)
            throw new ForbiddenDomainException("Only patients can inspect their personal audit trail.", "patient_role_required");

        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 100);

        var (items, totalCount) = await auditLogRepository.ListByPatientIdAsync(
            currentUserService.UserId,
            safePage,
            safePageSize,
            cancellationToken);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)safePageSize);

        var mapped = items
            .Select(a => new AuditLogResponse(
                a.Id,
                a.ActorUserId,
                a.ActorRole,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.MetadataJson,
                a.IpAddress,
                a.CreatedAtUtc))
            .ToList();

        return new PagedResponse<AuditLogResponse>(mapped, safePage, safePageSize, totalCount, totalPages);
    }
}
