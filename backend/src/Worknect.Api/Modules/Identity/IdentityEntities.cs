using System.Net;

namespace Worknect.Api.Modules.Identity.Entities;

public class User
{
    public Guid Id { get; set; }

    public string Email { get; set; } = null!;
    public string NormalizedEmail { get; set; } = null!;

    public DateTimeOffset? EmailVerifiedAt { get; set; }

    public string? PhoneNumber { get; set; }
    public DateTimeOffset? PhoneVerifiedAt { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsSuspended { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public UserCredential? Credential { get; set; }

    public ICollection<UserSession> Sessions { get; set; } = [];
    public ICollection<EmailVerificationToken> EmailVerificationTokens { get; set; } = [];
    public ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = [];
    public ICollection<AccountContext> AccountContexts { get; set; } = [];
}

public class UserCredential
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    public string? PasswordHash { get; set; }
    public DateTimeOffset? PasswordChangedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}

public class UserSession
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    public string SessionTokenHash { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset LastActivityAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }

    public IPAddress? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public User User { get; set; } = null!;
}

public class EmailVerificationToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = null!;

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public User User { get; set; } = null!;
}

public class PasswordResetToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = null!;

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public User User { get; set; } = null!;
}

public class AccountContext
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    public string AccountType { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}