using System.Security.Cryptography;

namespace Services.Security
{
    public static class PasswordManager
    {
        private const string Prefix = "PBKDF2";
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 100_000;

        public static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                KeySize);

            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPassword(string? storedPassword, string? providedPassword)
        {
            if (string.IsNullOrWhiteSpace(storedPassword) || string.IsNullOrWhiteSpace(providedPassword))
            {
                return false;
            }

            if (!IsHashedPassword(storedPassword))
            {
                return storedPassword == providedPassword;
            }

            string[] parts = storedPassword.Split('$', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4 || !int.TryParse(parts[1], out int iterations))
            {
                return false;
            }

            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expectedHash = Convert.FromBase64String(parts[3]);
            byte[] providedHash = Rfc2898DeriveBytes.Pbkdf2(
                providedPassword,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(providedHash, expectedHash);
        }

        public static bool IsLegacyPlainText(string? storedPassword)
        {
            return !string.IsNullOrWhiteSpace(storedPassword) && !IsHashedPassword(storedPassword);
        }

        private static bool IsHashedPassword(string storedPassword)
        {
            return storedPassword.StartsWith($"{Prefix}$", StringComparison.Ordinal);
        }
    }
}
