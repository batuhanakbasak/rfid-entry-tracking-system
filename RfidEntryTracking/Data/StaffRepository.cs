using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace RfidEntryTracking.Data
{
    public class StaffRecord
    {
        public int StaffId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public int OfficeId { get; set; }
        public string OfficeName { get; set; }
        public string Status { get; set; }
        public string StatusText { get { return RecordStatus.ToText(Status); } }
        public string FullName { get { return FirstName + " " + LastName; } }
        public string ComboText { get { return Status == RecordStatus.Active ? FullName : FullName + " (inactive)"; } }
    }

    public class StaffRepository
    {
        public List<StaffRecord> GetAll()
        {
            var list = new List<StaffRecord>();
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT s.StaffId, s.FirstName, s.LastName, s.OfficeId, o.Name, s.Status " +
                "FROM dbo.Staff s JOIN dbo.Offices o ON o.OfficeId = s.OfficeId " +
                "ORDER BY s.LastName, s.FirstName", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    list.Add(new StaffRecord
                    {
                        StaffId = reader.GetInt32(0),
                        FirstName = reader.GetString(1),
                        LastName = reader.GetString(2),
                        OfficeId = reader.GetInt32(3),
                        OfficeName = reader.GetString(4),
                        Status = reader.GetString(5)
                    });
                }
            }
            return list;
        }

        public int Insert(string firstName, string lastName, int officeId, bool active)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "INSERT INTO dbo.Staff (FirstName, LastName, OfficeId, Status) " +
                "OUTPUT INSERTED.StaffId VALUES (@First, @Last, @Office, @Status)", connection))
            {
                AddParameters(command, firstName, lastName, officeId, active);
                return (int)command.ExecuteScalar();
            }
        }

        public void Update(int staffId, string firstName, string lastName, int officeId, bool active)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "UPDATE dbo.Staff SET FirstName = @First, LastName = @Last, OfficeId = @Office, " +
                "Status = @Status WHERE StaffId = @Id", connection))
            {
                AddParameters(command, firstName, lastName, officeId, active);
                command.Parameters.Add("@Id", SqlDbType.Int).Value = staffId;
                command.ExecuteNonQuery();
            }
        }

        public void SetStatus(int staffId, bool active)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand("UPDATE dbo.Staff SET Status = @Status WHERE StaffId = @Id", connection))
            {
                command.Parameters.Add("@Status", SqlDbType.VarChar, 8).Value = RecordStatus.FromFlag(active);
                command.Parameters.Add("@Id", SqlDbType.Int).Value = staffId;
                command.ExecuteNonQuery();
            }
        }

        // Throws SqlException 547 when the staff member still has cards or visits.
        public void Delete(int staffId)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand("DELETE FROM dbo.Staff WHERE StaffId = @Id", connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = staffId;
                command.ExecuteNonQuery();
            }
        }

        private static void AddParameters(SqlCommand c, string first, string last, int officeId, bool active)
        {
            c.Parameters.Add("@First", SqlDbType.NVarChar, 80).Value = first;
            c.Parameters.Add("@Last", SqlDbType.NVarChar, 80).Value = last;
            c.Parameters.Add("@Office", SqlDbType.Int).Value = officeId;
            c.Parameters.Add("@Status", SqlDbType.VarChar, 8).Value = RecordStatus.FromFlag(active);
        }
    }
}
