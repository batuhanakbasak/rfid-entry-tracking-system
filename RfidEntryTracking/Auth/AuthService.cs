using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;

namespace RfidEntryTracking.Auth
{
    public class AuthService
    {
        // Used so an unknown username costs the same hashing time as a known one.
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
            catch (SqlException ex)
            {
                Logger.Error("Auth", "Login failed: the database could not be read.", ex);
                return LoginResult.Failure(LoginError.DatabaseUnavailable);
            }
            catch (InvalidOperationException ex)
            {
                Logger.Error("Auth", "Login failed: the database could not be read.", ex);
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

            // The schema only has dbo.Admins; every account is an Admin.
            return LoginResult.Success(new AuthSession(admin.AdminId, admin.Username, UserRole.Admin));
        }

        public const int MinPasswordLength = 8;
        public const int MaxPasswordLength = 128;

        public Task<ChangePasswordResult> ChangePasswordAsync(int adminId, string current, string newPassword, string confirm)
        {
            return Task.Run(() => ChangePassword(adminId, current, newPassword, confirm));
        }

        // Verifies the current password, then stores a new PBKDF2-SHA256 hash with a new random salt.
        // Passwords are never logged.
        public ChangePasswordResult ChangePassword(int adminId, string current, string newPassword, string confirm)
        {
            if (string.IsNullOrEmpty(current) || string.IsNullOrEmpty(newPassword) || string.IsNullOrEmpty(confirm))
            {
                return ChangePasswordResult.EmptyInput;
            }
            if (newPassword != confirm) { return ChangePasswordResult.Mismatch; }
            if (newPassword.Length < MinPasswordLength) { return ChangePasswordResult.TooShort; }
            if (newPassword.Length > MaxPasswordLength) { return ChangePasswordResult.TooLong; }
            if (newPassword == current) { return ChangePasswordResult.SameAsCurrent; }

            try
            {
                var admin = _admins.FindById(adminId);
                if (admin == null || !admin.IsActive || admin.PasswordAlgorithm != PasswordHasher.Pbkdf2Sha256)
                {
                    Logger.Warn("Auth", "Password change refused: account " + adminId + " is unavailable.");
                    return ChangePasswordResult.AccountUnavailable;
                }

                if (!PasswordHasher.Verify(current, admin.PasswordSalt, admin.PasswordHash, admin.PasswordWorkFactor))
                {
                    Logger.Warn("Auth", "Password change refused for admin " + adminId + ": current password was wrong.");
                    return ChangePasswordResult.WrongCurrent;
                }

                var salt = PasswordHasher.NewSalt();
                var hash = PasswordHasher.Hash(newPassword, salt, PasswordHasher.DefaultIterations);
                if (!_admins.UpdatePassword(adminId, admin.PasswordHash, hash, salt, PasswordHasher.DefaultIterations))
                {
                    Logger.Warn("Auth", "Password change for admin " + adminId + " lost a race with another change.");
                    return ChangePasswordResult.ChangedMeanwhile;
                }

                Logger.Info("Auth", "Password changed for admin " + adminId + ".");
                return ChangePasswordResult.Success;
            }
            catch (SqlException ex)
            {
                Logger.Error("Auth", "Password change failed: database unavailable.", ex);
                return ChangePasswordResult.DatabaseUnavailable;
            }
            catch (InvalidOperationException ex)
            {
                Logger.Error("Auth", "Password change failed: database unavailable.", ex);
                return ChangePasswordResult.DatabaseUnavailable;
            }
        }
    }
}
