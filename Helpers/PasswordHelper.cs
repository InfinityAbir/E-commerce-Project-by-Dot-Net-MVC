using System;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;

namespace Ecommerce.Helpers
{
    public static class PasswordHelper
    {
        // Iteration count for newly-hashed passwords. Bumped up from the
        // legacy fixed 10,000 to current OWASP guidance. Stored inline in
        // the hash so old hashes keep verifying at their original count
        // without forcing a password reset.
        private const int CurrentIterationCount = 210000;
        private const int LegacyIterationCount = 10000;

        public static string HashPassword(string password)
        {
            byte[] salt = new byte[128 / 8];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            string hashed = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: CurrentIterationCount,
                numBytesRequested: 256 / 8));

            return $"{CurrentIterationCount}.{Convert.ToBase64String(salt)}.{hashed}";
        }

        public static bool VerifyPassword(string password, string storedHash)
        {
            var parts = storedHash.Split('.');

            int iterationCount;
            byte[] salt;
            string expectedHash;

            if (parts.Length == 3)
            {
                // current format: iterations.salt.hash
                if (!int.TryParse(parts[0], out iterationCount)) return false;
                salt = Convert.FromBase64String(parts[1]);
                expectedHash = parts[2];
            }
            else if (parts.Length == 2)
            {
                // legacy format: salt.hash, fixed iteration count
                iterationCount = LegacyIterationCount;
                salt = Convert.FromBase64String(parts[0]);
                expectedHash = parts[1];
            }
            else
            {
                return false;
            }

            string hashed = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: iterationCount,
                numBytesRequested: 256 / 8));

            return CryptographicOperations.FixedTimeEquals(
                Convert.FromBase64String(hashed),
                Convert.FromBase64String(expectedHash));
        }
    }
}
