using Diaries.Application.Abstractions;
using Diaries.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diaries.Infrastructure.Persistence;

// DbContext principal do PostgreSQL. Implementa IUnitOfWork para manter transações atômicas na camada Application.
public sealed class DiariesDbContext(DbContextOptions<DiariesDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<CareLink> CareLinks => Set<CareLink>();
    public DbSet<Diary> Diaries => Set<Diary>();
    public DbSet<DiaryPage> DiaryPages => Set<DiaryPage>();
    public DbSet<DiaryShare> DiaryShares => Set<DiaryShare>();
    public DbSet<ClinicalAnnotation> ClinicalAnnotations => Set<ClinicalAnnotation>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DiariesDbContext).Assembly);
    }
}
