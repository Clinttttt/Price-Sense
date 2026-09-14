using System.Security.Cryptography;

namespace PriceSense.Api.Infrastructure.Authentication;

/// <summary>
/// PBKDF2-HMAC-SHA256 password hashing.
/// </summary>
/// <remarks>
/// Lives in <c>Infrastructure</c> rather than beside the login slice because it has two consumers:
/// the login handler and the startup seeder.
/// <para>
/// A per-password random salt and a fixed-time comparison are both load-bearing. Comparing hashes
/// with ordinary string equality leaks timing information about how many leading bytes matched.
/// </para>
/// </remarks>
public sealed class PasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;

    /// <summary>
    /// OWASP's floor for PBKDF2-HMAC-SHA256. Raising this invalidates nothing: the iteration count
    /// is stored in each hash, so existing passwords keep verifying against their original cost.
    /// </summary>
    private const int Iterations = 210_000;

    private const string Algorithm = "PBKDF2-SHA256";

    public string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

        byte[] key = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return string.Join('$', Algorithm, Iterations, Convert.ToBase64String(salt), Convert.ToBase64String(key));
    }

    public bool Verify(string password, string encodedHash)
    {
        string[] parts = encodedHash.Split('$');

        if (parts.Length != 4 ||
            parts[0] != Algorithm ||
            !int.TryParse(parts[1], out int iterations))
        {
            return false;
        }

        byte[] salt;
        byte[] expectedKey;

        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expectedKey = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] actualKey = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedKey.Length);

        return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
    }
}
