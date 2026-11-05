using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace RfidEntryTracking.Data
{
    public class OfficeRepository
    {
        public const string StatusActive = "active";
        public const string StatusInactive = "inactive";

        public List<Office> GetAll()
        {
            var offices = new List<Office>();

            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT OfficeId, Name, Status FROM dbo.Offices ORDER BY Name", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    offices.Add(new Office
                    {
                        OfficeId = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Status = reader.GetString(2)
                    });
                }
            }

            return offices;
        }

        public int Insert(string name, bool isActive)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "INSERT INTO dbo.Offices (Name, Status) OUTPUT INSERTED.OfficeId VALUES (@Name, @Status)", connection))
            {
                AddOfficeParameters(command, name, isActive);
                return (int)command.ExecuteScalar();
            }
        }

        public void Update(int officeId, string name, bool isActive)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "UPDATE dbo.Offices SET Name = @Name, Status = @Status WHERE OfficeId = @OfficeId", connection))
            {
                AddOfficeParameters(command, name, isActive);
                command.Parameters.Add("@OfficeId", SqlDbType.Int).Value = officeId;

                if (command.ExecuteNonQuery() == 0)
                {
                    throw new InvalidOperationException("Ofis bulunamadı. Liste yenilenmiş olabilir.");
                }
            }
        }

        public void Delete(int officeId)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "DELETE FROM dbo.Offices WHERE OfficeId = @OfficeId", connection))
            {
                command.Parameters.Add("@OfficeId", SqlDbType.Int).Value = officeId;

                if (command.ExecuteNonQuery() == 0)
                {
                    throw new InvalidOperationException("Ofis bulunamadı. Liste yenilenmiş olabilir.");
                }
            }
        }

        private static void AddOfficeParameters(SqlCommand command, string name, bool isActive)
        {
            command.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;
            command.Parameters.Add("@Status", SqlDbType.VarChar, 8).Value =
                isActive ? StatusActive : StatusInactive;
        }
    }
}
