using System.Security.Cryptography;
using System.Text;
using Diaries.Application.Abstractions;
using Diaries.Domain.ValueObjects;
using Diaries.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace Diaries.Infrastructure.Security;

// Serviço de criptografia autenticada AES-256-GCM.
// Garante confidencialidade e integridade em repouso: qualquer adulteração no banco (ciphertext, nonce, tag ou AAD) falha na decifragem.
public sealed class AesGcmEncryptionService : IEncryptionService
{
    private readonly byte[] _masterKey;
    private readonly int _keyVersion;

    public AesGcmEncryptionService(IOptions<EncryptionOptions> options)
    {
        var value = options.Value;
        if (string.IsNullOrWhiteSpace(value.MasterKey))
            throw new InvalidOperationException("ENCRYPTION_MASTER_KEY is not configured.");

        byte[] decodedKey;
        try
        {
            decodedKey = Convert.FromBase64String(value.MasterKey.Trim());
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException("ENCRYPTION_MASTER_KEY must be a valid Base64 string.", ex);
        }

        if (decodedKey.Length != 32)
            throw new InvalidOperationException($"ENCRYPTION_MASTER_KEY must decode to exactly 32 bytes (256 bits), got {decodedKey.Length} bytes.");

        // Rejeita explicitamente a chave placeholder zerada do .env.example para evitar rodar com chave insegura por engano.
        if (decodedKey.All(b => b == 0))
            throw new InvalidOperationException("ENCRYPTION_MASTER_KEY cannot be the all-zero placeholder key. Generate a secure 256-bit random key.");

        _masterKey = decodedKey;
        _keyVersion = value.KeyVersion > 0 ? value.KeyVersion : 1;
    }

    public EncryptedPayload Encrypt(string plaintext, string associatedData)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        ArgumentException.ThrowIfNullOrWhiteSpace(associatedData);

        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var aadBytes = Encoding.UTF8.GetBytes(associatedData);

        // Nonce aleatório de 96 bits (12 bytes) exclusivo para cada operação de escrita.
        var nonce = new byte[EncryptedPayload.ExpectedNonceLength];
        RandomNumberGenerator.Fill(nonce);

        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[EncryptedPayload.ExpectedTagLength];

        using var aesGcm = new AesGcm(_masterKey, EncryptedPayload.ExpectedTagLength);
        aesGcm.Encrypt(nonce, plaintextBytes, ciphertext, tag, aadBytes);

        return new EncryptedPayload(ciphertext, nonce, tag, _keyVersion);
    }

    public string Decrypt(EncryptedPayload payload, string associatedData)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentException.ThrowIfNullOrWhiteSpace(associatedData);

        var aadBytes = Encoding.UTF8.GetBytes(associatedData);
        var plaintextBytes = new byte[payload.Ciphertext.Length];

        using var aesGcm = new AesGcm(_masterKey, EncryptedPayload.ExpectedTagLength);
        aesGcm.Decrypt(payload.Nonce, payload.Ciphertext, payload.Tag, plaintextBytes, aadBytes);

        return Encoding.UTF8.GetString(plaintextBytes);
    }
}
