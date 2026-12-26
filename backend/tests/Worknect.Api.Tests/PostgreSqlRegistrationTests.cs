
using Microsoft.EntityFrameworkCore;
using Worknect.Api.Data;
using Worknect.Api.Modules.Identity.Entities;
using Worknect.Api.Modules.Identity.Registration;
using Worknect.Api.Modules.Identity.Security;

namespace Worknect.Api.Tests;

public sealed class PostgreSqlRegistrationTests
    : IClassFixture<PostgreSqlIntegrationFixture>
{
    private readonly PostgreSqlIntegrationFixture _fixture;

    public PostgreSqlRegistrationTests(
        PostgreSqlIntegrationFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task RegisterAsync_ValidInput_CreatesRecordsInPostgreSql()
    {
        await _fixture.ResetDatabaseAsync();

        await using var dbContext = _fixture.CreateDbContext();

        var service = new RegistrationService(
            dbContext,
            new FakePasswordHasher()
        );

        string email = $"candidate-{Guid.NewGuid():N}@example.com";

        var result = await service.RegisterAsync(
            email,
            "Worknect-Password-2026!"
        );

        Assert.Equal(RegistrationStatus.Created, result.Status);
        Assert.NotNull(result.UserId);

        var user = await dbContext.Users
            .SingleAsync(x => x.Id == result.UserId);

        var credential = await dbContext.UserCredentials
            .SingleAsync(x => x.UserId == result.UserId);

        var accountContext = await dbContext.AccountContexts
            .SingleAsync(x => x.UserId == result.UserId);

        Assert.Equal(email, user.Email);
        Assert.Equal(email.ToUpperInvariant(), user.NormalizedEmail);

        Assert.Equal("test-password-hash", credential.PasswordHash);

        Assert.Equal("Candidate", accountContext.AccountType);
        Assert.True(accountContext.IsActive);
    }

    [Fact]
    public async Task RegisterAsync_ExistingEmail_ReturnsAlreadyExists()
    {
        await _fixture.ResetDatabaseAsync();

        string email = $"existing-{Guid.NewGuid():N}@example.com";

        await using (var setupContext = _fixture.CreateDbContext())
        {
            setupContext.Users.Add(new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                IsActive = true,
                IsSuspended = false,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await setupContext.SaveChangesAsync();
        }

        await using var dbContext = _fixture.CreateDbContext();

        var service = new RegistrationService(
            dbContext,
            new FakePasswordHasher()
        );

        var result = await service.RegisterAsync(
            email,
            "Worknect-Password-2026!"
        );

        Assert.Equal(
            RegistrationStatus.AlreadyExists,
            result.Status
        );

        Assert.Null(result.UserId);

        Assert.Equal(
            1,
            await dbContext.Users.CountAsync(
                x => x.NormalizedEmail == email.ToUpperInvariant()
            )
        );

        Assert.Empty(await dbContext.UserCredentials.ToListAsync());
        Assert.Empty(await dbContext.AccountContexts.ToListAsync());
    }

    [Fact]
    public async Task RegisterAsync_ConcurrentDuplicateEmails_OnlyOneRegistrationSucceeds()
    {
        await _fixture.ResetDatabaseAsync();

        string email = $"concurrent-{Guid.NewGuid():N}@example.com";

        var barrierHasher = new SynchronizingPasswordHasher();

        await using var firstContext = _fixture.CreateDbContext();
        await using var secondContext = _fixture.CreateDbContext();

        var firstService = new RegistrationService(
            firstContext,
            barrierHasher
        );

        var secondService = new RegistrationService(
            secondContext,
            barrierHasher
        );

        Task<RegistrationResult> firstRegistration =
            firstService.RegisterAsync(
                email,
                "Worknect-Password-2026!"
            );

        Task<RegistrationResult> secondRegistration =
            secondService.RegisterAsync(
                email,
                "Worknect-Password-2026!"
            );

        RegistrationResult[] results = await Task.WhenAll(
            firstRegistration,
            secondRegistration
        );

        Assert.Single(
            results,
            result => result.Status == RegistrationStatus.Created
        );

        Assert.Single(
            results,
            result => result.Status == RegistrationStatus.AlreadyExists
        );

        await using var verificationContext =
            _fixture.CreateDbContext();

        string normalizedEmail = email.ToUpperInvariant();

        Assert.Equal(
            1,
            await verificationContext.Users.CountAsync(
                x => x.NormalizedEmail == normalizedEmail
            )
        );

        Assert.Equal(
            1,
            await verificationContext.UserCredentials.CountAsync()
        );

        Assert.Equal(
            1,
            await verificationContext.AccountContexts.CountAsync()
        );
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public Task<string> HashAsync(string password)
        {
            return Task.FromResult("test-password-hash");
        }

        public Task<bool> VerifyAsync(
            string password,
            string encodedHash)
        {
            return Task.FromResult(false);
        }
    }

    private sealed class SynchronizingPasswordHasher : IPasswordHasher
    {
        private readonly TaskCompletionSource<bool> _bothRequestsReachedHasher =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private int _requestCount;

        public async Task<string> HashAsync(string password)
        {
            if (Interlocked.Increment(ref _requestCount) == 2)
            {
                _bothRequestsReachedHasher.TrySetResult(true);
            }

            await _bothRequestsReachedHasher.Task;

            return "test-password-hash";
        }

        public Task<bool> VerifyAsync(
            string password,
            string encodedHash)
        {
            return Task.FromResult(false);
        }
    }
}
