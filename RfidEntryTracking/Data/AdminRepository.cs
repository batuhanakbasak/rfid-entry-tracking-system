using System.Data;
using System.Data.SqlClient;

namespace RfidEntryTracking.Data
{
    public class AdminRepository
    {
        public Admin FindByUsername(string username)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT AdminId, Username, PasswordHash, PasswordSalt, PasswordAlgorithm, PasswordWorkFactor, Status " +
                "FROM dbo.Admins WHERE Username = @Username", connection))
            {
                command.Parameters.AddWithValue("@Username", username);

                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new Admin
                    {
                        AdminId = reader.GetInt32(0),
                        Username = reader.GetString(1),
                        PasswordHash = (byte[])reader[2],
                        PasswordSalt = (byte[])reader[3],
                        PasswordAlgorithm = reader.GetString(4),
                        PasswordWorkFactor = reader.GetInt32(5),
                        Status = reader.GetString(6)
                    };
                }
            }
        }

        public Admin FindById(int adminId)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT AdminId, Username, PasswordHash, PasswordSalt, PasswordAlgorithm, PasswordWorkFactor, Status " +
                "FROM dbo.Admins WHERE AdminId = @AdminId", connection))
            {
                command.Parameters.AddWithValue("@AdminId", adminId);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) { return null; }
                    return new Admin
                    {
                        AdminId = reader.GetInt32(0),
                        Username = reader.GetString(1),
                        PasswordHash = (byte[])reader[2],
                        PasswordSalt = (byte[])reader[3],
                        PasswordAlgorithm = reader.GetString(4),
                        PasswordWorkFactor = reader.GetInt32(5),
                        Status = reader.GetString(6)
                    };
                }
            }
        }

        // Replaces the stored hash only if it is still the one the caller verified
        // (so a concurrent change is never overwritten). True = one row was updated.
        public bool UpdatePassword(int adminId, byte[] expectedOldHash, byte[] newHash, byte[] newSalt, int workFactor)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "UPDATE dbo.Admins SET PasswordHash = @NewHash, PasswordSalt = @NewSalt, " +
                "PasswordAlgorithm = @Algorithm, PasswordWorkFactor = @WorkFactor " +
                "WHERE AdminId = @AdminId AND PasswordHash = @OldHash AND Status = 'active'", connection))
            {
                command.Parameters.Add("@NewHash", SqlDbType.VarBinary, 256).Value = newHash;
                command.Parameters.Add("@NewSalt", SqlDbType.VarBinary, 64).Value = newSalt;
                command.Parameters.Add("@OldHash", SqlDbType.VarBinary, 256).Value = expectedOldHash;
                command.Parameters.AddWithValue("@Algorithm", Auth.PasswordHasher.Pbkdf2Sha256);
                command.Parameters.AddWithValue("@WorkFactor", workFactor);
                command.Parameters.AddWithValue("@AdminId", adminId);
                return command.ExecuteNonQuery() == 1;
            }
        }
    }
}
