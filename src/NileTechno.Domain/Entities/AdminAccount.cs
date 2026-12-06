using NileTechno.Domain.Enums;

namespace NileTechno.Domain.Entities;

/// <summary>
/// A store admin account. Mirrors <see cref="LoginAccount"/> column-for-column, but
/// lives in its own table (Ec_Admin) so the same e-mail can be a normal customer
/// account and an admin account at the same time.
/// </summary>
public class AdminAccount
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string AuthProvider { get; set; } = LoginAuthProvider.Password;
    public string? GoogleSubject { get; set; }
    public string? GoogleSignInToken { get; set; }
    public string FullName { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
    public bool IsBlocked { get; set; }
    public DateTime? BlockedAt { get; set; }
    public int LoyaltyPoints { get; set; }
    public string? Phone { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiresAtUtc { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
