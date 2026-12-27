using Diaries.Domain.Exceptions;
using Diaries.Domain.ValueObjects;

namespace Diaries.Domain.Entities;

// Página individual de um caderno.
// O conteúdo textual nunca é armazenado em texto puro: persiste apenas os bytes cifrados em AES-256-GCM.
public sealed class DiaryPage
{
    public Guid Id { get; private set; }
    public Guid DiaryId { get; private set; }
    public int PageNumber { get; private set; }
    public string? Title { get; private set; }
    public int? MoodScore { get; private set; }
    public string? MoodTag { get; private set; }
    public DateOnly EntryDate { get; private set; }

    public byte[] EncryptedContent { get; private set; } = [];
    public byte[] ContentNonce { get; private set; } = [];
    public byte[] ContentTag { get; private set; } = [];
    public int KeyVersion { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public Diary? Diary { get; private set; }

    private DiaryPage() { }

    public static DiaryPage Create(
        Guid id,
        Guid diaryId,
        int pageNumber,
        string? title,
        DateOnly entryDate,
        int? moodScore,
        string? moodTag,
        EncryptedPayload encryptedContent)
    {
        if (id == Guid.Empty)
            throw new DomainException("Page ID is required.", "invalid_page_id");

        if (diaryId == Guid.Empty)
            throw new DomainException("Diary ID is required.", "invalid_diary_id");

        if (pageNumber <= 0)
            throw new DomainException("Page number must be greater than zero.", "invalid_page_number");

        ValidateMood(moodScore, moodTag);
        var now = DateTime.UtcNow;

        return new DiaryPage
        {
            Id = id,
            DiaryId = diaryId,
            PageNumber = pageNumber,
            Title = NormalizeTitle(title),
            EntryDate = entryDate,
            MoodScore = moodScore,
            MoodTag = NormalizeMoodTag(moodTag),
            EncryptedContent = encryptedContent.Ciphertext,
            ContentNonce = encryptedContent.Nonce,
            ContentTag = encryptedContent.Tag,
            KeyVersion = encryptedContent.KeyVersion,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void Update(
        string? title,
        DateOnly entryDate,
        int? moodScore,
        string? moodTag,
        EncryptedPayload encryptedContent)
    {
        ValidateMood(moodScore, moodTag);

        Title = NormalizeTitle(title);
        EntryDate = entryDate;
        MoodScore = moodScore;
        MoodTag = NormalizeMoodTag(moodTag);
        EncryptedContent = encryptedContent.Ciphertext;
        ContentNonce = encryptedContent.Nonce;
        ContentTag = encryptedContent.Tag;
        KeyVersion = encryptedContent.KeyVersion;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public EncryptedPayload GetEncryptedPayload() =>
        new(EncryptedContent, ContentNonce, ContentTag, KeyVersion);

    private static string? NormalizeTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return null;

        var trimmed = title.Trim();
        if (trimmed.Length > 150)
            throw new DomainException("Page title must be at most 150 characters.", "invalid_page_title");

        return trimmed;
    }

    private static void ValidateMood(int? moodScore, string? moodTag)
    {
        if (moodScore is < 1 or > 5)
            throw new DomainException("Mood score must be between 1 and 5.", "invalid_mood_score");

        if (moodTag is not null && moodTag.Trim().Length > 50)
            throw new DomainException("Mood tag must be at most 50 characters.", "invalid_mood_tag");
    }

    private static string? NormalizeMoodTag(string? moodTag) =>
        string.IsNullOrWhiteSpace(moodTag) ? null : moodTag.Trim();
}
