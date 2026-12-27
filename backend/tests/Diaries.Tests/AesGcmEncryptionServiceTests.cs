using System.Security.Cryptography;
using Diaries.Domain.ValueObjects;
using Diaries.Infrastructure.Options;
using Diaries.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Xunit;

namespace Diaries.Tests;

// Testes de confidencialidade, integridade (AEAD) e validação de chave do serviço AES-256-GCM.
public sealed class AesGcmEncryptionServiceTests
{
    private static AesGcmEncryptionService CreateService()
    {
        var key = new byte[32];
        RandomNumberGenerator.Fill(key);

        var options = Microsoft.Extensions.Options.Options.Create(new EncryptionOptions
        {
            MasterKey = Convert.ToBase64String(key),
            KeyVersion = 1
        });

        return new AesGcmEncryptionService(options);
    }

    [Fact]
    public void EncryptAndDecrypt_ShouldRoundTripUnicodeContent()
    {
        var service = CreateService();
        const string plaintext = "Hoje me senti mais tranquilo — a sessão ajudou muito com a ansiedade. 🌱";
        const string aad = "diary-page:1234567890abcdef";

        var encrypted = service.Encrypt(plaintext, aad);
        var decrypted = service.Decrypt(encrypted, aad);

        Assert.Equal(plaintext, decrypted);
        Assert.Equal(EncryptedPayload.ExpectedNonceLength, encrypted.Nonce.Length);
        Assert.Equal(EncryptedPayload.ExpectedTagLength, encrypted.Tag.Length);
    }

    [Fact]
    public void Encrypt_SamePlaintextTwice_MustUseDifferentNoncesAndProduceDifferentCiphertexts()
    {
        var service = CreateService();
        const string plaintext = "Repeated secret thought";
        const string aad = "diary-page:same-id";

        var first = service.Encrypt(plaintext, aad);
        var second = service.Encrypt(plaintext, aad);

        Assert.NotEqual(first.Nonce, second.Nonce);
        Assert.NotEqual(first.Ciphertext, second.Ciphertext);
    }

    [Fact]
    public void Decrypt_WithTamperedCiphertextOrWrongAssociatedData_MustFailAuthentication()
    {
        var service = CreateService();
        var encrypted = service.Encrypt("Sensitive mental health note", "diary-page:original-id");

        // Troca de AAD (simula mover o ciphertext para outro registro no banco).
        Assert.ThrowsAny<CryptographicException>(() => service.Decrypt(encrypted, "diary-page:other-id"));

        // Adulteração de 1 bit no ciphertext.
        var tamperedCiphertext = (byte[])encrypted.Ciphertext.Clone();
        tamperedCiphertext[0] ^= 0xFF;
        var tamperedPayload = new EncryptedPayload(tamperedCiphertext, encrypted.Nonce, encrypted.Tag, encrypted.KeyVersion);

        Assert.ThrowsAny<CryptographicException>(() => service.Decrypt(tamperedPayload, "diary-page:original-id"));
    }

    [Fact]
    public void Constructor_WithAllZeroPlaceholderKey_MustThrow()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new EncryptionOptions
        {
            MasterKey = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA="
        });

        Assert.Throws<InvalidOperationException>(() => new AesGcmEncryptionService(options));
    }
}
