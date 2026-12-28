using System.Security.Cryptography;

namespace Auth.Models;

/// <summary>
/// PBKDF2-based password hasher using the ASP.NET Core Identity format (v3):
/// 0x01 | 16-byte salt | 32-byte subkey.
/// </summary>
public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

        var result = new byte[1 + SaltSize + KeySize];
        result[0] = 0x01;
        salt.CopyTo(result, 1);
        key.CopyTo(result, 1 + SaltSize);

        return Convert.ToBase64String(result);
    }

    public static bool Verify(string password, string hash)
    {
        byte[] decoded;
        try
        {
            decoded = Convert.FromBase64String(hash);
        }
        catch (FormatException)
        {
            return false;
        }

        if (decoded.Length != 1 + SaltSize + KeySize || decoded[0] != 0x01)
        {
            return false;
        }

        var salt = decoded.AsSpan(1, SaltSize).ToArray();
        var expected = decoded.AsSpan(1 + SaltSize, KeySize).ToArray();
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
