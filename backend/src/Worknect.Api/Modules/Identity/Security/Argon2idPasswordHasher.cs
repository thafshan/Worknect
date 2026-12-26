using System.Security.Cryptography;
using System.Text;
using TopSecret.Cryptography;

namespace Worknect.Api.Modules.Identity.Security;

public sealed class Argon2idPasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;

    private const int MemorySize = 19_456;
    private const int Iterations = 3;
    private const int DegreeOfParallelism = 1;

    private const string HashPrefix =
        "$worknect-argon2id$v=1$m=19456,t=3,p=1$";

    public async Task<string> HashAsync(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException(
                "Password cannot be empty.",
                nameof(password)
            );
        }

        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

        try
        {
            using var argon2 = new Argon2id(passwordBytes)
            {
                Salt = salt,
                MemorySize = MemorySize,
                Iterations = Iterations,
                DegreeOfParallelism = DegreeOfParallelism
            };

            byte[] hash = await argon2.GetBytesAsync(HashSize);

            try
            {
                return HashPrefix
                    + Convert.ToBase64String(salt).TrimEnd('=')
                    + "$"
                    + Convert.ToBase64String(hash).TrimEnd('=');
            }
            finally
            {
                CryptographicOperations.ZeroMemory(hash);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }

    public async Task<bool> VerifyAsync(
        string password,
        string encodedHash)
    {
        if (string.IsNullOrEmpty(password) ||
            string.IsNullOrEmpty(encodedHash))
        {
            return false;
        }

        if (!encodedHash.StartsWith(
                HashPrefix,
                StringComparison.Ordinal))
        {
            return false;
        }

        string[] parts = encodedHash.Split('$');

        if (parts.Length != 6 ||
            parts[0] != string.Empty ||
            parts[1] != "worknect-argon2id" ||
            parts[2] != "v=1" ||
            parts[3] != "m=19456,t=3,p=1")
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;

        try
        {
            salt = Convert.FromBase64String(
                AddBase64Padding(parts[4])
            );

            expectedHash = Convert.FromBase64String(
                AddBase64Padding(parts[5])
            );
        }
        catch (FormatException)
        {
            return false;
        }

        if (salt.Length != SaltSize ||
            expectedHash.Length != HashSize)
        {
            return false;
        }

        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

        try
        {
            using var argon2 = new Argon2id(passwordBytes)
            {
                Salt = salt,
                MemorySize = MemorySize,
                Iterations = Iterations,
                DegreeOfParallelism = DegreeOfParallelism
            };

            byte[] actualHash = await argon2.GetBytesAsync(HashSize);

            try
            {
                return CryptographicOperations.FixedTimeEquals(
                    actualHash,
                    expectedHash
                );
            }
            finally
            {
                CryptographicOperations.ZeroMemory(actualHash);
                CryptographicOperations.ZeroMemory(expectedHash);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }

    private static string AddBase64Padding(string value)
    {
        int remainder = value.Length % 4;

        return remainder switch
        {
            0 => value,
            2 => value + "==",
            3 => value + "=",
            _ => throw new FormatException("Invalid Base64 value.")
        };
    }
}