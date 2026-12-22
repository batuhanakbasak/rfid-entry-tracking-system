using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using RfidEntryTracking.Data;

namespace RfidEntryTracking.Auth
{
    public class AuthService
    {
        // Kullanıcı bulunamadığında da aynı maliyetli hash çalışsın diye kullanılır.
        private static readonly byte[] DummySalt = new byte[16];
        private const int DummyIterations = 600000;

        private readonly AdminRepository _admins;

        public AuthService()
            : this(new AdminRepository())
        {
        }

        public AuthService(AdminRepository admins)
        {
            _admins = admins;
        }

        public Task<LoginResult> LoginAsync(string username, string password)
        {
            return Task.Run(() => Login(username, password));
        }

        private LoginResult Login(string username, string password)
        {
            username = (username ?? string.Empty).Trim();
            if (username.Length == 0 || string.IsNullOrEmpty(password))
            {
                return LoginResult.Failure(LoginError.InvalidInput);
            }

            Admin admin;
            try
            {
                admin = _admins.FindByUsername(username);
            }
            catch (SqlException)
            {
                return LoginResult.Failure(LoginError.DatabaseUnavailable);
            }
            catch (InvalidOperationException)
            {
                return LoginResult.Failure(LoginError.DatabaseUnavailable);
            }

            if (admin == null || !admin.IsActive || admin.PasswordAlgorithm != PasswordHasher.Pbkdf2Sha256)
            {
                PasswordHasher.Hash(password, DummySalt, DummyIterations);
                return LoginResult.Failure(LoginError.InvalidCredentials);
            }

            if (!PasswordHasher.Verify(password, admin.PasswordSalt, admin.PasswordHash, admin.PasswordWorkFactor))
            {
                return LoginResult.Failure(LoginError.InvalidCredentials);
            }

            // Şema yalnız dbo.Admins içerir; her hesap Admin rolündedir.
            return LoginResult.Success(new AuthSession(admin.AdminId, admin.Username, UserRole.Admin));
        }
    }
}
