using System.Security.Cryptography;
using Serilog;

namespace kTracker.Server.Services
{
    /// <summary>
    /// Предоставляет методы для хэширования и верификации паролей.
    /// </summary>
    public class HashService(int saltSize, int hashSize, int iterations)
    {
        private readonly int _saltSize = saltSize;

        private readonly int _hashSize = hashSize;

        private readonly int _iterations = iterations;

        public string HashPassword(string password)
        {
            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[_saltSize];
            rng.GetBytes(salt);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, _iterations, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(_hashSize);

            return $"{_iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }

        public bool VerifyPassword(string password, string hashedPassword)
        {
            var parts = hashedPassword.Split(':');
            if (parts.Length != 3) return false;

            var iterations = int.Parse(parts[0]);
            var salt = Convert.FromBase64String(parts[1]);
            var hash = Convert.FromBase64String(parts[2]);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
            var computedHash = pbkdf2.GetBytes(_hashSize);

            return CryptographicOperations.FixedTimeEquals(hash, computedHash);
        }
    }
}
