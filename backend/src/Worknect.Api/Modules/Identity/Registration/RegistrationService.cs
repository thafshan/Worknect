
using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Worknect.Api.Data;
using Worknect.Api.Modules.Identity.Entities;
using Worknect.Api.Modules.Identity.Security;

namespace Worknect.Api.Modules.Identity.Registration;

public sealed class RegistrationService : IRegistrationService
{
    private const int MinimumPasswordLength = 12;
    private const int MaximumPasswordLength = 128;
    private const int MaximumPasswordBytes = 1024;

    private readonly WorknectDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;

    public RegistrationService(
        WorknectDbContext dbContext,
        IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegistrationResult> RegisterAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrEmpty(password))
        {
            return new RegistrationResult(
                RegistrationStatus.InvalidInput
            );
        }

        string cleanEmail = email.Trim();

        if (cleanEmail.Length > 320 ||
            !new EmailAddressAttribute().IsValid(cleanEmail))
        {
            return new RegistrationResult(
                RegistrationStatus.InvalidInput
            );
        }

        if (password.Length < MinimumPasswordLength ||
            password.Length > MaximumPasswordLength ||
            string.IsNullOrWhiteSpace(password) ||
            Encoding.UTF8.GetByteCount(password) > MaximumPasswordBytes)
        {
            return new RegistrationResult(
                RegistrationStatus.InvalidInput
            );
        }

        string normalizedEmail = cleanEmail.ToUpperInvariant();

        bool emailExists = await _dbContext.Users
            .AnyAsync(
                user => user.NormalizedEmail == normalizedEmail,
                cancellationToken
            );

        if (emailExists)
        {
            return new RegistrationResult(
                RegistrationStatus.AlreadyExists
            );
        }

        string passwordHash = await _passwordHasher.HashAsync(password);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        Guid userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            Email = cleanEmail,
            NormalizedEmail = normalizedEmail,
            EmailVerifiedAt = null,
            IsActive = true,
            IsSuspended = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        var credential = new UserCredential
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            PasswordHash = passwordHash,
            PasswordChangedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        var accountContext = new AccountContext
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AccountType = "Candidate",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Users.Add(user);
        _dbContext.UserCredentials.Add(credential);
        _dbContext.AccountContexts.Add(accountContext);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            // Remove failed entities from the DbContext change tracker.
            _dbContext.ChangeTracker.Clear();

            // Handle only the expected duplicate-email constraint.
            if (exception.InnerException is PostgresException postgresException &&
                postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
                postgresException.ConstraintName == "uq_users_normalized_email")
            {
                return new RegistrationResult(
                    RegistrationStatus.AlreadyExists
                );
            }

            // Allow unexpected database errors to propagate.
            throw;
        }

        return new RegistrationResult(
            RegistrationStatus.Created,
            userId
        );
    }
}
