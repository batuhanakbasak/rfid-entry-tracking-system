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
    }
}
