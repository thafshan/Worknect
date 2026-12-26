
using Worknect.Api.Modules.Identity.Security;

namespace Worknect.Api.Tests;

public class PasswordHasherTests
{
    private readonly IPasswordHasher _passwordHasher =
        new Argon2idPasswordHasher();

    [Fact]
    public async Task HashAsync_SamePassword_ProducesDifferentHashes()
    {
        const string password = "Worknect-Test-Password-2026!";

        string firstHash = await _passwordHasher.HashAsync(password);
        string secondHash = await _passwordHasher.HashAsync(password);

        Assert.NotEqual(firstHash, secondHash);
    }

    [Fact]
    public async Task VerifyAsync_CorrectPassword_ReturnsTrue()
    {
        const string password = "Worknect-Test-Password-2026!";

        string hash = await _passwordHasher.HashAsync(password);

        bool result = await _passwordHasher.VerifyAsync(
            password,
            hash
        );

        Assert.True(result);
    }

    [Fact]
    public async Task VerifyAsync_IncorrectPassword_ReturnsFalse()
    {
        const string password = "Worknect-Test-Password-2026!";
        const string incorrectPassword = "Wrong-Password-2026!";

        string hash = await _passwordHasher.HashAsync(password);

        bool result = await _passwordHasher.VerifyAsync(
            incorrectPassword,
            hash
        );

        Assert.False(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-hash")]
    [InlineData("$not-an-argon2-hash$")]
    [InlineData("$worknect-argon2id$v=1$m=19456,t=3,p=1$%%%$%%%")]
    public async Task VerifyAsync_MalformedHash_ReturnsFalse(
        string malformedHash)
    {
        bool result = await _passwordHasher.VerifyAsync(
            "Some-Password-2026!",
            malformedHash
        );

        Assert.False(result);
    }

    [Fact]
    public async Task VerifyAsync_UnsupportedParameters_ReturnsFalse()
    {
        const string unsupportedHash =
            "$worknect-argon2id$v=1$m=1024,t=1,p=1$" +
            "AQIDBAUGBwgJCgsMDQ4PEA$" +
            "AQIDBAUGBwgJCgsMDQ4PEBESExQVFhcYGRobHB0eHyA";

        bool result = await _passwordHasher.VerifyAsync(
            "Some-Password-2026!",
            unsupportedHash
        );

        Assert.False(result);
    }

    [Fact]
    public async Task HashAsync_StoresExpectedAlgorithmParameters()
    {
        string hash = await _passwordHasher.HashAsync(
            "Worknect-Test-Password-2026!"
        );

        Assert.StartsWith(
            "$worknect-argon2id$v=1$m=19456,t=3,p=1$",
            hash
        );
    }
}
