using Diaries.Domain.Exceptions;
using Diaries.Domain.ValueObjects;

namespace Diaries.Domain.Entities;

// Anotação clínica feita por um profissional de saúde mental sobre um caderno (ou página específica).
// Pode ser visível ao paciente (orientação terapêutica) ou privada (registro clínico exclusivo do profissional).
public sealed class ClinicalAnnotation
{
    public Guid Id { get; private set; }
    public Guid DiaryId { get; private set; }
    public Guid? DiaryPageId { get; private set; }
    public Guid ProfessionalId { get; private set; }
    public bool IsVisibleToPatient { get; private set; }

    public byte[] EncryptedContent { get; private set; } = [];
    public byte[] ContentNonce { get; private set; } = [];
    public byte[] ContentTag { get; private set; } = [];
    public int KeyVersion { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public Diary? Diary { get; private set; }
    public DiaryPage? DiaryPage { get; private set; }
    public User? Professional { get; private set; }

    private ClinicalAnnotation() { }

    public static ClinicalAnnotation Create(
        Guid id,
        Guid diaryId,
        Guid? diaryPageId,
        Guid professionalId,
        bool isVisibleToPatient,
        EncryptedPayload encryptedContent)
    {
        if (id == Guid.Empty)
            throw new DomainException("Annotation ID is required.", "invalid_annotation_id");

        if (diaryId == Guid.Empty || professionalId == Guid.Empty)
            throw new DomainException("Diary and professional identifiers are required.", "invalid_annotation");

        var now = DateTime.UtcNow;

        return new ClinicalAnnotation
        {
            Id = id,
            DiaryId = diaryId,
            DiaryPageId = diaryPageId,
            ProfessionalId = professionalId,
            IsVisibleToPatient = isVisibleToPatient,
            EncryptedContent = encryptedContent.Ciphertext,
            ContentNonce = encryptedContent.Nonce,
            ContentTag = encryptedContent.Tag,
            KeyVersion = encryptedContent.KeyVersion,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void Update(Guid actorProfessionalId, bool isVisibleToPatient, EncryptedPayload encryptedContent)
    {
        if (ProfessionalId != actorProfessionalId)
            throw new ForbiddenDomainException("Only the authoring professional can update this annotation.", "not_annotation_author");

        IsVisibleToPatient = isVisibleToPatient;
        EncryptedContent = encryptedContent.Ciphertext;
        ContentNonce = encryptedContent.Nonce;
        ContentTag = encryptedContent.Tag;
        KeyVersion = encryptedContent.KeyVersion;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public EncryptedPayload GetEncryptedPayload() =>
        new(EncryptedContent, ContentNonce, ContentTag, KeyVersion);
}
