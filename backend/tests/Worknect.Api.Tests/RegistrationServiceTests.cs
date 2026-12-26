
using Microsoft.EntityFrameworkCore;
using Worknect.Api.Data;
using Worknect.Api.Modules.Identity.Entities;
using Worknect.Api.Modules.Identity.Registration;
using Worknect.Api.Modules.Identity.Security;

namespace Worknect.Api.Tests;

public class RegistrationServiceTests : IDisposable
{
    private readonly WorknectDbContext _context;
    private readonly FakePasswordHasher _passwordHasher;
    private readonly RegistrationService _registrationService;

    public RegistrationServiceTests()
    {
        var options = new DbContextOptionsBuilder<WorknectDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new WorknectDbContext(options);
        _passwordHasher = new FakePasswordHasher();

        _registrationService = new RegistrationService(
            _context,
            _passwordHasher
        );
    }

    [Fact]
    public async Task RegisterAsync_ValidInput_CreatesUserCredentialAndCandidateContext()
    {
        var result = await _registrationService.RegisterAsync(
            "candidate@example.com",
            "Worknect-Password-2026!"
        );

        Assert.Equal(RegistrationStatus.Created, result.Status);
        Assert.NotNull(result.UserId);

        var user = await _context.Users.SingleAsync();
        var credential = await _context.UserCredentials.SingleAsync();
        var accountContext = await _context.AccountContexts.SingleAsync();

        Assert.Equal(result.UserId, user.Id);
        Assert.Equal("candidate@example.com", user.Email);
        Assert.Equal("CANDIDATE@EXAMPLE.COM", user.NormalizedEmail);

        Assert.Null(user.EmailVerifiedAt);
        Assert.True(user.IsActive);
        Assert.False(user.IsSuspended);

        Assert.Equal(user.Id, credential.UserId);
        Assert.Equal("test-password-hash", credential.PasswordHash);

        Assert.Equal(user.Id, accountContext.UserId);
        Assert.Equal("Candidate", accountContext.AccountType);
        Assert.True(accountContext.IsActive);
    }

    [Fact]
    public async Task RegisterAsync_ExistingEmail_ReturnsAlreadyExists()
    {
        _context.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "candidate@example.com",
            NormalizedEmail = "CANDIDATE@EXAMPLE.COM",
            IsActive = true,
            IsSuspended = false,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });

        await _context.SaveChangesAsync();

        var result = await _registrationService.RegisterAsync(
            "CANDIDATE@example.com",
            "Worknect-Password-2026!"
        );

        Assert.Equal(
            RegistrationStatus.AlreadyExists,
            result.Status
        );

        Assert.Null(result.UserId);
        Assert.Equal(1, await _context.Users.CountAsync());
        Assert.Equal(0, await _context.UserCredentials.CountAsync());
        Assert.Equal(0, await _context.AccountContexts.CountAsync());

        Assert.Null(_passwordHasher.LastPassword);
    }

    [Fact]
    public async Task RegisterAsync_InvalidEmail_ReturnsInvalidInput()
    {
        var result = await _registrationService.RegisterAsync(
            "not-an-email",
            "Worknect-Password-2026!"
        );

        Assert.Equal(
            RegistrationStatus.InvalidInput,
            result.Status
        );

        Assert.Equal(0, await _context.Users.CountAsync());
        Assert.Null(_passwordHasher.LastPassword);
    }

    [Fact]
    public async Task RegisterAsync_WeakPassword_ReturnsInvalidInput()
    {
        var result = await _registrationService.RegisterAsync(
            "candidate@example.com",
            "short"
        );

        Assert.Equal(
            RegistrationStatus.InvalidInput,
            result.Status
        );

        Assert.Equal(0, await _context.Users.CountAsync());
        Assert.Null(_passwordHasher.LastPassword);
    }

    [Fact]
    public async Task RegisterAsync_PreservesPasswordWhitespace()
    {
        const string password = "  Worknect-Password-2026!  ";

        var result = await _registrationService.RegisterAsync(
            "candidate@example.com",
            password
        );

        Assert.Equal(RegistrationStatus.Created, result.Status);
        Assert.Equal(password, _passwordHasher.LastPassword);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string? LastPassword { get; private set; }

        public Task<string> HashAsync(string password)
        {
            LastPassword = password;

            return Task.FromResult("test-password-hash");
        }

        public Task<bool> VerifyAsync(
            string password,
            string encodedHash)
        {
            return Task.FromResult(false);
        }
    }
}
