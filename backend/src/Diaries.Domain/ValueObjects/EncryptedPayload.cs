using Diaries.Domain.Exceptions;

namespace Diaries.Domain.ValueObjects;

// Representa um texto sensível já criptografado com AES-256-GCM.
// Separar ciphertext, nonce (12 bytes) e authentication tag (16 bytes) garante integridade e facilita rotação de chaves via KeyVersion.
public sealed record EncryptedPayload
{
    public const int ExpectedNonceLength = 12;
    public const int ExpectedTagLength = 16;

    public byte[] Ciphertext { get; }
    public byte[] Nonce { get; }
    public byte[] Tag { get; }
    public int KeyVersion { get; }

    public EncryptedPayload(byte[] ciphertext, byte[] nonce, byte[] tag, int keyVersion = 1)
    {
        if (ciphertext is null)
            throw new DomainException("Encrypted ciphertext cannot be null.", "invalid_ciphertext");

        if (nonce is null || nonce.Length != ExpectedNonceLength)
            throw new DomainException($"AES-GCM nonce must be exactly {ExpectedNonceLength} bytes.", "invalid_nonce");

        if (tag is null || tag.Length != ExpectedTagLength)
            throw new DomainException($"AES-GCM authentication tag must be exactly {ExpectedTagLength} bytes.", "invalid_tag");

        if (keyVersion <= 0)
            throw new DomainException("Key version must be positive.", "invalid_key_version");

        Ciphertext = ciphertext;
        Nonce = nonce;
        Tag = tag;
        KeyVersion = keyVersion;
    }
}
