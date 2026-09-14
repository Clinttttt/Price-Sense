namespace PriceSense.Api.Domain;

public enum UserRole
{
    /// <summary>May read everything and write reference data, observations, and imports.</summary>
    Administrator = 0
}

/// <summary>
/// An authenticated operator. Public analytics require no account; only writes do, so this exists
/// to protect the dataset rather than to personalise anything.
/// </summary>
public sealed class User
{
    private User()
    {
        Email = string.Empty;
        PasswordHash = string.Empty;
        DisplayName = string.Empty;
    }

    public Guid Id { get; private set; }

    /// <summary>Stored lowercase so lookups are case-insensitive without a functional index.</summary>
    public string Email { get; private set; }

    public string PasswordHash { get; private set; }

    public string DisplayName { get; private set; }

    public UserRole Role { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static User Create(
        string email,
        string passwordHash,
        string displayName,
        UserRole role,
        DateTime utcNow) => new()
        {
            Id = Guid.CreateVersion7(),
            Email = NormalizeEmail(email),
            PasswordHash = passwordHash,
            DisplayName = displayName.Trim(),
            Role = role,
            CreatedAt = utcNow
        };

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
