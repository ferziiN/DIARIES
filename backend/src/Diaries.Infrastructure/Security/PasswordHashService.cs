using Diaries.Application.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace Diaries.Infrastructure.Security;

// Utiliza o PasswordHasher padrão do ASP.NET Core (PBKDF2 com HMAC-SHA512 e salt aleatório por senha).
public sealed class PasswordHashService : IPasswordHashService
{
    private readonly PasswordHasher<object> _hasher = new();
    private static readonly object SentinelUser = new();

    public string HashPassword(string plainPassword) =>
        _hasher.HashPassword(SentinelUser, plainPassword);

    public bool VerifyPassword(string passwordHash, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) || string.IsNullOrEmpty(plainPassword))
            return false;

        var result = _hasher.VerifyHashedPassword(SentinelUser, passwordHash, plainPassword);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
