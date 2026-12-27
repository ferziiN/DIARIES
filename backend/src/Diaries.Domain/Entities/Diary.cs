using Diaries.Domain.Exceptions;

namespace Diaries.Domain.Entities;

// Caderno emocional do paciente.
// Implementa o núcleo do padrão Locker (Privacy by Default): todo caderno nasce trancado (IsLocked = true).
public sealed class Diary
{
    private readonly List<DiaryPage> _pages = [];
    private readonly List<DiaryShare> _shares = [];
    private readonly List<ClinicalAnnotation> _annotations = [];

    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? ColorHex { get; private set; }

    // Privacidade por padrão: enquanto true, nenhum profissional consegue ler o caderno ou suas páginas.
    public bool IsLocked { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public User? Owner { get; private set; }
    public IReadOnlyCollection<DiaryPage> Pages => _pages.AsReadOnly();
    public IReadOnlyCollection<DiaryShare> Shares => _shares.AsReadOnly();
    public IReadOnlyCollection<ClinicalAnnotation> Annotations => _annotations.AsReadOnly();

    private Diary() { }

    public static Diary Create(Guid ownerId, string title, string? description = null, string? colorHex = null)
    {
        if (ownerId == Guid.Empty)
            throw new DomainException("Diary owner is required.", "invalid_owner");

        var trimmedTitle = ValidateTitle(title);
        var normalizedColor = ValidateColorHex(colorHex);
        var now = DateTime.UtcNow;

        return new Diary
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Title = trimmedTitle,
            Description = NormalizeDescription(description),
            ColorHex = normalizedColor,
            // Garantia explícita de Privacy by Default (Locker fechado no nascimento do caderno).
            IsLocked = true,
            IsArchived = false,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void UpdateDetails(Guid actorUserId, string title, string? description, string? colorHex)
    {
        EnsureOwner(actorUserId);
        Title = ValidateTitle(title);
        Description = NormalizeDescription(description);
        ColorHex = ValidateColorHex(colorHex);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Archive(Guid actorUserId)
    {
        EnsureOwner(actorUserId);
        IsArchived = true;
        // Ao arquivar, trancamos o caderno por segurança para evitar leitura acidental por terceiros.
        IsLocked = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    // Destranca o caderno para permitir que compartilhamentos explícitos (DiaryShare) passem a conceder leitura.
    public void Unlock(Guid actorUserId)
    {
        EnsureOwner(actorUserId);
        if (IsArchived)
            throw new DomainException("Archived diaries cannot be unlocked.", "diary_archived");

        IsLocked = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    // Tranca o caderno novamente, bloqueando imediatamente a leitura por qualquer profissional na API.
    public void Lock(Guid actorUserId)
    {
        EnsureOwner(actorUserId);
        IsLocked = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    // Compartilha o caderno com um profissional específico que já possua CareLink ativo.
    // Exige que o caderno esteja destrancado para garantir consentimento explícito em duas etapas.
    public DiaryShare ShareWith(Guid actorUserId, CareLink careLink)
    {
        EnsureOwner(actorUserId);

        if (IsArchived)
            throw new DomainException("Archived diaries cannot be shared.", "diary_archived");

        if (IsLocked)
            throw new DomainException("Unlock the diary before sharing it with a professional.", "diary_is_locked");

        if (!careLink.IsActive || careLink.PatientId != OwnerId)
            throw new ForbiddenDomainException("An active care link with this professional is required to share a diary.", "active_care_link_required");

        var existingActiveShare = _shares.FirstOrDefault(s => s.ProfessionalId == careLink.ProfessionalId && s.IsActive);
        if (existingActiveShare is not null)
            throw new ConflictDomainException("Diary is already shared with this professional.", "diary_already_shared");

        var share = DiaryShare.Create(Id, careLink.ProfessionalId, careLink.Id, OwnerId);
        _shares.Add(share);
        UpdatedAtUtc = DateTime.UtcNow;
        return share;
    }

    public void RevokeShare(Guid actorUserId, Guid professionalId)
    {
        EnsureOwner(actorUserId);

        var activeShare = _shares.FirstOrDefault(s => s.ProfessionalId == professionalId && s.IsActive)
            ?? throw new NotFoundDomainException("No active share found for this professional.", "share_not_found");

        activeShare.Revoke();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    // Regra central do Locker: um profissional só acessa o caderno se TODAS as condições forem verdadeiras simultaneamente:
    // (1) caderno não arquivado, (2) caderno destrancado, (3) vínculo terapêutico ativo e (4) compartilhamento ativo.
    public bool CanBeAccessedByProfessional(Guid professionalId, bool hasActiveCareLink)
    {
        if (IsArchived || IsLocked || !hasActiveCareLink)
            return false;

        return _shares.Any(s => s.ProfessionalId == professionalId && s.IsActive);
    }

    public void EnsureOwner(Guid actorUserId)
    {
        if (OwnerId != actorUserId)
            throw new ForbiddenDomainException("Only the diary owner can perform this action.", "not_diary_owner");
    }

    private static string ValidateTitle(string title)
    {
        var trimmed = title?.Trim() ?? string.Empty;
        if (trimmed.Length is < 1 or > 150)
            throw new DomainException("Diary title must be between 1 and 150 characters.", "invalid_diary_title");
        return trimmed;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var trimmed = description.Trim();
        if (trimmed.Length > 500)
            throw new DomainException("Diary description must be at most 500 characters.", "invalid_diary_description");

        return trimmed;
    }

    private static string? ValidateColorHex(string? colorHex)
    {
        if (string.IsNullOrWhiteSpace(colorHex))
            return null;

        var trimmed = colorHex.Trim();
        if (trimmed.Length != 7 || trimmed[0] != '#' || !trimmed[1..].All(Uri.IsHexDigit))
            throw new DomainException("ColorHex must follow the #RRGGBB format.", "invalid_color_hex");

        return trimmed.ToUpperInvariant();
    }
}
