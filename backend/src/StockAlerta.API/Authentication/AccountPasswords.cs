using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using StockAlerta.Domain.Entities;

namespace StockAlerta.API.Authentication;

public sealed class AccountPasswords
{
    private readonly PasswordHasher<string> _hasher = new();
    private readonly string _dummyHash;

    public AccountPasswords()
    {
        // También hacemos una verificación de hash cuando el correo no existe.
        _dummyHash = Hash("missing", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
    }

    public string Hash(string email, string password) => _hasher.HashPassword(email, password);

    public bool Verify(User? user, string password)
    {
        var result = _hasher.VerifyHashedPassword(user?.Email ?? "missing", user?.PasswordHash ?? _dummyHash, password);
        return user is not null && result != PasswordVerificationResult.Failed;
    }
}
