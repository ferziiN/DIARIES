using Diaries.Domain.Exceptions;

namespace Diaries.Domain.Entities;

// Registro de autorização explícita de um caderno para um profissional específico.
// Mantemos RevokedAtUtc em vez de apagar a linha para preservar rastreabilidade histórica.
public sealed class DiaryShare
{
    public Guid Id { get; private set; }
    public Guid DiaryId { get; private set; }
    public Guid ProfessionalId { get; private set; }
    public Guid CareLinkId { get; private set; }
    public Guid GrantedByPatientId { get; private set; }
    public DateTime GrantedAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }

    public Diary? Diary { get; private set; }
    public User? Professional { get; private set; }
    public CareLink? CareLink { get; private set; }

    public bool IsActive => RevokedAtUtc is null;

    private DiaryShare() { }

    public static DiaryShare Create(Guid diaryId, Guid professionalId, Guid careLinkId, Guid grantedByPatientId)
    {
        if (diaryId == Guid.Empty || professionalId == Guid.Empty || careLinkId == Guid.Empty || grantedByPatientId == Guid.Empty)
            throw new DomainException("All identifiers are required to create a diary share.", "invalid_diary_share");

        return new DiaryShare
        {
            Id = Guid.NewGuid(),
            DiaryId = diaryId,
            ProfessionalId = professionalId,
            CareLinkId = careLinkId,
            GrantedByPatientId = grantedByPatientId,
            GrantedAtUtc = DateTime.UtcNow
        };
    }

    public void Revoke()
    {
        if (RevokedAtUtc is null)
            RevokedAtUtc = DateTime.UtcNow;
    }
}
