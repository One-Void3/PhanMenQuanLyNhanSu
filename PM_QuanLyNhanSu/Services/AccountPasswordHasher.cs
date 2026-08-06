using System.Security.Cryptography;
using System.Text;

namespace PM_QuanLyNhanSu.Services;

public static class AccountPasswordHasher
{
    private const string AlgorithmName =
        "PBKDF2-SHA256";

    private const int IterationCount =
        210_000;

    private const int SaltSize =
        16;

    private const int HashSize =
        32;

    public static string Hash(
        string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            password);

        byte[] salt =
            RandomNumberGenerator.GetBytes(
                SaltSize);

        byte[] hash =
            Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                IterationCount,
                HashAlgorithmName.SHA256,
                HashSize);

        return $"{AlgorithmName}${IterationCount}$"
               + $"{Convert.ToBase64String(salt)}$"
               + Convert.ToBase64String(hash);
    }

    public static PasswordVerificationResult Verify(
        string password,
        string storedValue)
    {
        if (string.IsNullOrEmpty(password)
            || string.IsNullOrWhiteSpace(storedValue))
        {
            return PasswordVerificationResult.Failed;
        }

        if (storedValue.StartsWith(
                AlgorithmName + "$",
                StringComparison.Ordinal))
        {
            return VerifyPbkdf2(
                password,
                storedValue);
        }

        /*
         * Hỗ trợ tạm dữ liệu seed cũ đang lưu chuỗi thuần.
         * Khi xác thực thành công, NeedsRehash = true để đổi sang PBKDF2.
         */
        bool legacyMatches =
            FixedTimeTextEquals(
                password,
                storedValue);

        return legacyMatches
            ? new PasswordVerificationResult(
                true,
                true)
            : PasswordVerificationResult.Failed;
    }

    private static PasswordVerificationResult VerifyPbkdf2(
        string password,
        string storedValue)
    {
        try
        {
            string[] parts =
                storedValue.Split('$');

            if (parts.Length != 4
                || parts[0] != AlgorithmName
                || !int.TryParse(
                    parts[1],
                    out int iterations)
                || iterations <= 0)
            {
                return PasswordVerificationResult.Failed;
            }

            byte[] salt =
                Convert.FromBase64String(
                    parts[2]);

            byte[] expectedHash =
                Convert.FromBase64String(
                    parts[3]);

            byte[] actualHash =
                Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    iterations,
                    HashAlgorithmName.SHA256,
                    expectedHash.Length);

            bool matches =
                CryptographicOperations.FixedTimeEquals(
                    actualHash,
                    expectedHash);

            return matches
                ? new PasswordVerificationResult(
                    true,
                    iterations < IterationCount)
                : PasswordVerificationResult.Failed;
        }
        catch (
            FormatException)
        {
            return PasswordVerificationResult.Failed;
        }
        catch (
            CryptographicException)
        {
            return PasswordVerificationResult.Failed;
        }
    }

    private static bool FixedTimeTextEquals(
        string left,
        string right)
    {
        byte[] leftHash =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(left));

        byte[] rightHash =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(right));

        return CryptographicOperations.FixedTimeEquals(
            leftHash,
            rightHash);
    }
}

public readonly record struct PasswordVerificationResult(
    bool IsValid,
    bool NeedsRehash)
{
    public static PasswordVerificationResult Failed =>
        new(false, false);
}