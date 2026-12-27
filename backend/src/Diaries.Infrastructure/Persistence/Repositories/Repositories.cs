using Diaries.Application.Abstractions;
using Diaries.Domain.Entities;
using Diaries.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Diaries.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(DiariesDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        dbContext.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        await dbContext.Users.AddAsync(user, cancellationToken);
}

public sealed class CareLinkRepository(DiariesDbContext dbContext) : ICareLinkRepository
{
    public Task<CareLink?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.CareLinks
            .Include(c => c.Patient)
            .Include(c => c.Professional)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<CareLink?> GetActiveOrPendingBetweenAsync(Guid patientId, Guid professionalId, CancellationToken cancellationToken = default) =>
        dbContext.CareLinks
            .FirstOrDefaultAsync(
                c => c.PatientId == patientId
                     && c.ProfessionalId == professionalId
                     && (c.Status == CareLinkStatus.Pending || c.Status == CareLinkStatus.Active),
                cancellationToken);

    public Task<CareLink?> GetActiveBetweenAsync(Guid patientId, Guid professionalId, CancellationToken cancellationToken = default) =>
        dbContext.CareLinks
            .FirstOrDefaultAsync(
                c => c.PatientId == patientId
                     && c.ProfessionalId == professionalId
                     && c.Status == CareLinkStatus.Active,
                cancellationToken);

    public async Task<IReadOnlyList<CareLink>> ListByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.CareLinks
            .AsNoTracking()
            .Include(c => c.Patient)
            .Include(c => c.Professional)
            .Where(c => c.PatientId == userId || c.ProfessionalId == userId)
            .OrderByDescending(c => c.RequestedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(CareLink careLink, CancellationToken cancellationToken = default) =>
        await dbContext.CareLinks.AddAsync(careLink, cancellationToken);
}

public sealed class DiaryRepository(DiariesDbContext dbContext) : IDiaryRepository
{
    public Task<Diary?> GetByIdAsync(Guid id, bool includeShares = false, bool includePages = false, CancellationToken cancellationToken = default)
    {
        IQueryable<Diary> query = dbContext.Diaries.Include(d => d.Owner);

        if (includeShares)
            query = query.Include(d => d.Shares).ThenInclude(s => s.Professional);

        if (includePages)
            query = query.Include(d => d.Pages);

        return query.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Diary>> ListByOwnerIdAsync(Guid ownerId, bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Diaries
            .AsNoTracking()
            .Include(d => d.Pages)
            .Include(d => d.Shares)
            .Where(d => d.OwnerId == ownerId);

        if (!includeArchived)
            query = query.Where(d => !d.IsArchived);

        return await query
            .OrderByDescending(d => d.UpdatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Diary>> ListSharedWithProfessionalAsync(Guid professionalId, CancellationToken cancellationToken = default) =>
        await dbContext.Diaries
            .AsNoTracking()
            .Include(d => d.Owner)
            .Include(d => d.Pages)
            // Filtra direto no banco garantindo que o profissional só veja cadernos não arquivados, destrancados,
            // com compartilhamento ativo e vínculo terapêutico (CareLink) ativo.
            .Where(d => !d.IsArchived
                        && !d.IsLocked
                        && d.Shares.Any(s => s.ProfessionalId == professionalId
                                             && s.RevokedAtUtc == null
                                             && s.CareLink != null
                                             && s.CareLink.Status == CareLinkStatus.Active))
            .OrderByDescending(d => d.UpdatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DiaryShare>> ListActiveSharesByCareLinkAsync(Guid careLinkId, CancellationToken cancellationToken = default) =>
        await dbContext.DiaryShares
            .Where(s => s.CareLinkId == careLinkId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

    public async Task<int> GetNextPageNumberAsync(Guid diaryId, CancellationToken cancellationToken = default)
    {
        var maxPageNumber = await dbContext.DiaryPages
            .Where(p => p.DiaryId == diaryId)
            .MaxAsync(p => (int?)p.PageNumber, cancellationToken);

        return (maxPageNumber ?? 0) + 1;
    }

    public Task<DiaryPage?> GetPageByIdAsync(Guid diaryId, Guid pageId, CancellationToken cancellationToken = default) =>
        dbContext.DiaryPages.FirstOrDefaultAsync(p => p.DiaryId == diaryId && p.Id == pageId, cancellationToken);

    public async Task<IReadOnlyList<DiaryPage>> ListPagesByDiaryIdAsync(Guid diaryId, CancellationToken cancellationToken = default) =>
        await dbContext.DiaryPages
            .AsNoTracking()
            .Where(p => p.DiaryId == diaryId)
            .OrderBy(p => p.PageNumber)
            .ToListAsync(cancellationToken);

    public async Task AddDiaryAsync(Diary diary, CancellationToken cancellationToken = default) =>
        await dbContext.Diaries.AddAsync(diary, cancellationToken);

    public async Task AddShareAsync(DiaryShare share, CancellationToken cancellationToken = default) =>
        await dbContext.DiaryShares.AddAsync(share, cancellationToken);

    public async Task AddPageAsync(DiaryPage page, CancellationToken cancellationToken = default) =>
        await dbContext.DiaryPages.AddAsync(page, cancellationToken);

    public void RemovePage(DiaryPage page) =>
        dbContext.DiaryPages.Remove(page);
}

public sealed class ClinicalAnnotationRepository(DiariesDbContext dbContext) : IClinicalAnnotationRepository
{
    public Task<ClinicalAnnotation?> GetByIdAsync(Guid diaryId, Guid annotationId, CancellationToken cancellationToken = default) =>
        dbContext.ClinicalAnnotations
            .Include(a => a.Professional)
            .FirstOrDefaultAsync(a => a.DiaryId == diaryId && a.Id == annotationId, cancellationToken);

    public async Task<IReadOnlyList<ClinicalAnnotation>> ListForPatientAsync(Guid diaryId, CancellationToken cancellationToken = default) =>
        await dbContext.ClinicalAnnotations
            .AsNoTracking()
            .Include(a => a.Professional)
            .Where(a => a.DiaryId == diaryId && a.IsVisibleToPatient)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ClinicalAnnotation>> ListForProfessionalAsync(Guid diaryId, Guid professionalId, CancellationToken cancellationToken = default) =>
        await dbContext.ClinicalAnnotations
            .AsNoTracking()
            .Include(a => a.Professional)
            .Where(a => a.DiaryId == diaryId && a.ProfessionalId == professionalId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(ClinicalAnnotation annotation, CancellationToken cancellationToken = default) =>
        await dbContext.ClinicalAnnotations.AddAsync(annotation, cancellationToken);

    public void Remove(ClinicalAnnotation annotation) =>
        dbContext.ClinicalAnnotations.Remove(annotation);
}

public sealed class AuditLogRepository(DiariesDbContext dbContext) : IAuditLogRepository
{
    public async Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default) =>
        await dbContext.AuditLogs.AddAsync(auditLog, cancellationToken);

    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> ListByPatientIdAsync(
        Guid patientId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.AuditLogs
            .AsNoTracking()
            .Where(a => a.PatientId == patientId);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
