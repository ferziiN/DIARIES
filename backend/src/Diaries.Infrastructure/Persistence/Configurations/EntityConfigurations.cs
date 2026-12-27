using Diaries.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Diaries.Infrastructure.Persistence.Configurations;

// Mapeamentos explícitos em snake_case seguem a convenção idiomática do PostgreSQL.
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id).HasColumnName("id");
        builder.Property(u => u.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
        builder.Property(u => u.PasswordHash).HasColumnName("password_hash").HasMaxLength(512).IsRequired();
        builder.Property(u => u.FullName).HasColumnName("full_name").HasMaxLength(150).IsRequired();
        builder.Property(u => u.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(u => u.ProfessionalLicense).HasColumnName("professional_license").HasMaxLength(64);
        builder.Property(u => u.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.Property(u => u.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(u => u.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("ux_users_email");
    }
}

public sealed class CareLinkConfiguration : IEntityTypeConfiguration<CareLink>
{
    public void Configure(EntityTypeBuilder<CareLink> builder)
    {
        builder.ToTable("care_links");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id");
        builder.Property(c => c.PatientId).HasColumnName("patient_id").IsRequired();
        builder.Property(c => c.ProfessionalId).HasColumnName("professional_id").IsRequired();
        builder.Property(c => c.RequestedByUserId).HasColumnName("requested_by_user_id").IsRequired();
        builder.Property(c => c.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(c => c.RequestedAtUtc).HasColumnName("requested_at_utc").IsRequired();
        builder.Property(c => c.AcceptedAtUtc).HasColumnName("accepted_at_utc");
        builder.Property(c => c.RevokedAtUtc).HasColumnName("revoked_at_utc");

        builder.HasOne(c => c.Patient)
            .WithMany()
            .HasForeignKey(c => c.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Professional)
            .WithMany()
            .HasForeignKey(c => c.ProfessionalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.PatientId, c.ProfessionalId, c.Status })
            .HasDatabaseName("ix_care_links_patient_professional_status");
    }
}

public sealed class DiaryConfiguration : IEntityTypeConfiguration<Diary>
{
    public void Configure(EntityTypeBuilder<Diary> builder)
    {
        builder.ToTable("diaries");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id).HasColumnName("id");
        builder.Property(d => d.OwnerId).HasColumnName("owner_id").IsRequired();
        builder.Property(d => d.Title).HasColumnName("title").HasMaxLength(150).IsRequired();
        builder.Property(d => d.Description).HasColumnName("description").HasMaxLength(500);
        builder.Property(d => d.ColorHex).HasColumnName("color_hex").HasMaxLength(7);
        builder.Property(d => d.IsLocked).HasColumnName("is_locked").HasDefaultValue(true).IsRequired();
        builder.Property(d => d.IsArchived).HasColumnName("is_archived").HasDefaultValue(false).IsRequired();
        builder.Property(d => d.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(d => d.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

        builder.HasOne(d => d.Owner)
            .WithMany()
            .HasForeignKey(d => d.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(d => d.Pages).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(d => d.Shares).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(d => d.Annotations).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(d => new { d.OwnerId, d.IsArchived })
            .HasDatabaseName("ix_diaries_owner_archived");
    }
}

public sealed class DiaryPageConfiguration : IEntityTypeConfiguration<DiaryPage>
{
    public void Configure(EntityTypeBuilder<DiaryPage> builder)
    {
        builder.ToTable("diary_pages");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.DiaryId).HasColumnName("diary_id").IsRequired();
        builder.Property(p => p.PageNumber).HasColumnName("page_number").IsRequired();
        builder.Property(p => p.Title).HasColumnName("title").HasMaxLength(150);
        builder.Property(p => p.MoodScore).HasColumnName("mood_score");
        builder.Property(p => p.MoodTag).HasColumnName("mood_tag").HasMaxLength(50);
        builder.Property(p => p.EntryDate).HasColumnName("entry_date").IsRequired();

        // Dados sensíveis sempre armazenados como bytea (AES-256-GCM).
        builder.Property(p => p.EncryptedContent).HasColumnName("encrypted_content").HasColumnType("bytea").IsRequired();
        builder.Property(p => p.ContentNonce).HasColumnName("content_nonce").HasColumnType("bytea").IsRequired();
        builder.Property(p => p.ContentTag).HasColumnName("content_tag").HasColumnType("bytea").IsRequired();
        builder.Property(p => p.KeyVersion).HasColumnName("key_version").HasDefaultValue(1).IsRequired();

        builder.Property(p => p.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(p => p.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

        builder.HasOne(p => p.Diary)
            .WithMany(d => d.Pages)
            .HasForeignKey(p => p.DiaryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.DiaryId, p.PageNumber })
            .IsUnique()
            .HasDatabaseName("ux_diary_pages_diary_page_number");
    }
}

public sealed class DiaryShareConfiguration : IEntityTypeConfiguration<DiaryShare>
{
    public void Configure(EntityTypeBuilder<DiaryShare> builder)
    {
        builder.ToTable("diary_shares");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id).HasColumnName("id");
        builder.Property(s => s.DiaryId).HasColumnName("diary_id").IsRequired();
        builder.Property(s => s.ProfessionalId).HasColumnName("professional_id").IsRequired();
        builder.Property(s => s.CareLinkId).HasColumnName("care_link_id").IsRequired();
        builder.Property(s => s.GrantedByPatientId).HasColumnName("granted_by_patient_id").IsRequired();
        builder.Property(s => s.GrantedAtUtc).HasColumnName("granted_at_utc").IsRequired();
        builder.Property(s => s.RevokedAtUtc).HasColumnName("revoked_at_utc");

        builder.HasOne(s => s.Diary)
            .WithMany(d => d.Shares)
            .HasForeignKey(s => s.DiaryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Professional)
            .WithMany()
            .HasForeignKey(s => s.ProfessionalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.CareLink)
            .WithMany()
            .HasForeignKey(s => s.CareLinkId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => new { s.DiaryId, s.ProfessionalId, s.RevokedAtUtc })
            .HasDatabaseName("ix_diary_shares_diary_professional_revoked");
    }
}

public sealed class ClinicalAnnotationConfiguration : IEntityTypeConfiguration<ClinicalAnnotation>
{
    public void Configure(EntityTypeBuilder<ClinicalAnnotation> builder)
    {
        builder.ToTable("clinical_annotations");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id).HasColumnName("id");
        builder.Property(a => a.DiaryId).HasColumnName("diary_id").IsRequired();
        builder.Property(a => a.DiaryPageId).HasColumnName("diary_page_id");
        builder.Property(a => a.ProfessionalId).HasColumnName("professional_id").IsRequired();
        builder.Property(a => a.IsVisibleToPatient).HasColumnName("is_visible_to_patient").IsRequired();

        // Anotações clínicas também são criptografadas em repouso (bytea).
        builder.Property(a => a.EncryptedContent).HasColumnName("encrypted_content").HasColumnType("bytea").IsRequired();
        builder.Property(a => a.ContentNonce).HasColumnName("content_nonce").HasColumnType("bytea").IsRequired();
        builder.Property(a => a.ContentTag).HasColumnName("content_tag").HasColumnType("bytea").IsRequired();
        builder.Property(a => a.KeyVersion).HasColumnName("key_version").HasDefaultValue(1).IsRequired();

        builder.Property(a => a.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(a => a.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

        builder.HasOne(a => a.Diary)
            .WithMany(d => d.Annotations)
            .HasForeignKey(a => a.DiaryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.DiaryPage)
            .WithMany()
            .HasForeignKey(a => a.DiaryPageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(a => a.Professional)
            .WithMany()
            .HasForeignKey(a => a.ProfessionalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.DiaryId, a.IsVisibleToPatient })
            .HasDatabaseName("ix_clinical_annotations_diary_visibility");

        builder.HasIndex(a => new { a.DiaryId, a.ProfessionalId })
            .HasDatabaseName("ix_clinical_annotations_diary_professional");
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id).HasColumnName("id");
        builder.Property(a => a.PatientId).HasColumnName("patient_id").IsRequired();
        builder.Property(a => a.ActorUserId).HasColumnName("actor_user_id").IsRequired();
        builder.Property(a => a.ActorRole).HasColumnName("actor_role").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(a => a.Action).HasColumnName("action").HasConversion<string>().HasMaxLength(64).IsRequired();
        builder.Property(a => a.EntityType).HasColumnName("entity_type").HasMaxLength(64).IsRequired();
        builder.Property(a => a.EntityId).HasColumnName("entity_id").IsRequired();
        builder.Property(a => a.MetadataJson).HasColumnName("metadata_json").HasColumnType("text");
        builder.Property(a => a.IpAddress).HasColumnName("ip_address").HasMaxLength(64);
        builder.Property(a => a.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasIndex(a => new { a.PatientId, a.CreatedAtUtc })
            .HasDatabaseName("ix_audit_logs_patient_created_at");
    }
}
