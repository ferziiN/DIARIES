namespace Diaries.Infrastructure.Options;

public sealed class EncryptionOptions
{
    public const string SectionName = "Encryption";

    // Chave mestra em Base64 com exatamente 32 bytes (256 bits) para AES-256-GCM.
    public string MasterKey { get; set; } = string.Empty;
    public int KeyVersion { get; set; } = 1;
}

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "Diaries.API";
    public string Audience { get; set; } = "Diaries.Client";
    public int ExpirationMinutes { get; set; } = 120;
}
