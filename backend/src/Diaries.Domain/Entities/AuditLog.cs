using Diaries.Domain.Enums;

namespace Diaries.Domain.Entities;

// Trilha de auditoria imutável (LGPD): registra ações sensíveis vinculadas ao paciente sem jamais gravar conteúdo em texto puro.
public sealed class AuditLog
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public UserRole ActorRole { get; private set; }
    public AuditAction Action { get; private set; }
    public string EntityType { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public string? MetadataJson { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private AuditLog() { }

    public static AuditLog Create(
        Guid patientId,
        Guid actorUserId,
        UserRole actorRole,
        AuditAction action,
        string entityType,
        Guid entityId,
        string? metadataJson = null,
        string? ipAddress = null)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            ActorUserId = actorUserId,
            ActorRole = actorRole,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            MetadataJson = metadataJson,
            IpAddress = ipAddress,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}
