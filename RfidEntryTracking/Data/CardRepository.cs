using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace RfidEntryTracking.Data
{
    public enum CardLookup
    {
        NotFound,
        Active,
        Inactive   // card or its owner is inactive
    }

    public class CardRecord
    {
        public int CardId { get; set; }
        public string Uid { get; set; }
        public int StaffId { get; set; }
        public string StaffName { get; set; }
        public string Status { get; set; }
        public string StatusText { get { return RecordStatus.ToText(Status); } }
        public DateTime AssignedAtLocal { get; set; }
    }

    public class CardRepository
    {
        public List<CardRecord> GetAll()
        {
            var list = new List<CardRecord>();
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT c.CardId, c.Uid, c.StaffId, s.FirstName, s.LastName, c.Status, c.AssignedAtUtc " +
                "FROM dbo.Cards c JOIN dbo.Staff s ON s.StaffId = c.StaffId " +
                "ORDER BY s.LastName, s.FirstName, c.Uid", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    list.Add(new CardRecord
                    {
                        CardId = reader.GetInt32(0),
                        Uid = reader.GetString(1),
                        StaffId = reader.GetInt32(2),
                        StaffName = reader.GetString(3) + " " + reader.GetString(4),
                        Status = reader.GetString(5),
                        AssignedAtLocal = DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc).ToLocalTime()
                    });
                }
            }
            return list;
        }

        // Throws SqlException 2627 / 2601 when the new UID belongs to another card.
        public void Update(int cardId, string uid, int staffId, bool active)
        {
            Execute("UPDATE dbo.Cards SET Uid = @Uid, StaffId = @StaffId, Status = @Status WHERE CardId = @Id", cardId,
                c =>
                {
                    c.Parameters.Add("@Uid", SqlDbType.VarChar, 20).Value = uid;
                    c.Parameters.Add("@StaffId", SqlDbType.Int).Value = staffId;
                    c.Parameters.Add("@Status", SqlDbType.VarChar, 8).Value = RecordStatus.FromFlag(active);
                });
        }

        public void SetStatus(int cardId, bool active)
        {
            Execute("UPDATE dbo.Cards SET Status = @Status WHERE CardId = @Id", cardId,
                c => c.Parameters.Add("@Status", SqlDbType.VarChar, 8).Value = RecordStatus.FromFlag(active));
        }

        public void Delete(int cardId)
        {
            Execute("DELETE FROM dbo.Cards WHERE CardId = @Id", cardId, null);
        }

        private static void Execute(string sql, int cardId, Action<SqlCommand> addParameters)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = cardId;
                if (addParameters != null) { addParameters(command); }
                command.ExecuteNonQuery();
            }
        }

        public CardLookup Find(string uid, out string staffName)
        {
            staffName = null;
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT c.Status, s.Status, s.FirstName, s.LastName FROM dbo.Cards c " +
                "JOIN dbo.Staff s ON s.StaffId = c.StaffId WHERE c.Uid = @Uid", connection))
            {
                command.Parameters.Add("@Uid", SqlDbType.VarChar, 20).Value = uid;
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return CardLookup.NotFound;
                    }

                    staffName = reader.GetString(2) + " " + reader.GetString(3);
                    var active = reader.GetString(0) == RecordStatus.Active && reader.GetString(1) == RecordStatus.Active;
                    return active ? CardLookup.Active : CardLookup.Inactive;
                }
            }
        }

        // Throws SqlException (2627 / 2601) when the UID already exists.
        public void Insert(string uid, int staffId, bool active)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "INSERT INTO dbo.Cards (Uid, StaffId, Status) VALUES (@Uid, @StaffId, @Status)", connection))
            {
                command.Parameters.Add("@Uid", SqlDbType.VarChar, 20).Value = uid;
                command.Parameters.Add("@StaffId", SqlDbType.Int).Value = staffId;
                command.Parameters.Add("@Status", SqlDbType.VarChar, 8).Value = RecordStatus.FromFlag(active);
                command.ExecuteNonQuery();
            }
        }
    }
}
