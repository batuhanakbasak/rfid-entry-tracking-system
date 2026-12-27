using System;
using System.Security.Cryptography;

namespace RfidEntryTracking.Auth
{
    public static class PasswordHasher
    {
        public const string Pbkdf2Sha256 = "PBKDF2-SHA256";
        private const int HashLength = 32;
        private const int SaltLength = 16;
        public const int DefaultIterations = 600000;

        // A fresh random salt for every password that is stored.
        public static byte[] NewSalt()
        {
            var salt = new byte[SaltLength];
            using (var rng = RandomNumberGenerator.Create()) { rng.GetBytes(salt); }
            return salt;
        }

        public static byte[] Hash(string password, byte[] salt, int iterations)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(
                password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(HashLength);
            }
        }

        public static bool Verify(string password, byte[] salt, byte[] expectedHash, int iterations)
        {
            var actual = Hash(password, salt, iterations);
            return FixedTimeEquals(actual, expectedHash);
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            var diff = 0;
            for (var i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }
            return diff == 0;
        }
    }
}
