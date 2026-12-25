using System;
using System.Data;
using System.Data.SqlClient;

namespace RfidEntryTracking.Data
{
    public enum AttendanceOutcome
    {
        In,          // visit opened
        Out,         // visit closed by the card tap
        Duplicate,   // same person tapped again within the debounce window: nothing written
        NotFound,
        Inactive     // card or staff inactive: nothing written
    }

    public class AttendanceResult
    {
        public AttendanceOutcome Outcome { get; set; }
        public string StaffName { get; set; }
        public bool ClosedExpiredVisit { get; set; } // an overdue visit was auto-closed first
    }

    public class AttendanceRepository
    {
        public const int AutoCheckoutHours = 24;
        public const int DebounceSeconds = 10;

        // One transaction per tap. The staff row is locked (UPDLOCK) so two taps of the same
        // person, even with different cards, are handled one after the other.
        // State is per staff member, never per card.
        public AttendanceResult Record(string uid)
        {
            using (var connection = Db.OpenConnection())
            using (var tx = connection.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    var result = RecordInTransaction(connection, tx, uid);
                    tx.Commit();
                    return result;
                }
                catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                {
                    // Open-visit unique index fired: another tap won the race.
                    tx.Rollback();
                    return new AttendanceResult { Outcome = AttendanceOutcome.Duplicate };
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        private static AttendanceResult RecordInTransaction(SqlConnection c, SqlTransaction tx, string uid)
        {
            int staffId, officeId;
            string name;
            using (var cmd = new SqlCommand(
                "SELECT s.StaffId, s.OfficeId, s.FirstName, s.LastName, s.Status, c.Status " +
                "FROM dbo.Cards c JOIN dbo.Staff s WITH (UPDLOCK, ROWLOCK) ON s.StaffId = c.StaffId " +
                "WHERE c.Uid = @Uid", c, tx))
            {
                cmd.Parameters.Add("@Uid", SqlDbType.VarChar, 20).Value = uid;
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) { return new AttendanceResult { Outcome = AttendanceOutcome.NotFound }; }
                    staffId = r.GetInt32(0);
                    officeId = r.GetInt32(1);
                    name = r.GetString(2) + " " + r.GetString(3);
                    if (r.GetString(4) != "active" || r.GetString(5) != "active")
                    {
                        return new AttendanceResult { Outcome = AttendanceOutcome.Inactive, StaffName = name };
                    }
                }
            }

            // An overdue visit is closed at entry + 24h first, so this tap starts a fresh visit.
            bool closedExpired;
            using (var cmd = new SqlCommand(ExpiredCloseSql + " AND StaffId = @StaffId", c, tx))
            {
                cmd.Parameters.Add("@StaffId", SqlDbType.Int).Value = staffId;
                closedExpired = cmd.ExecuteNonQuery() > 0;
            }

            long? openId = null;
            int? openAgeSeconds = null;
            using (var cmd = new SqlCommand(
                "SELECT TOP 1 AttendanceId, DATEDIFF(SECOND, EnteredAtUtc, SYSUTCDATETIME()) " +
                "FROM dbo.Attendance WHERE StaffId = @StaffId AND LeftAtUtc IS NULL", c, tx))
            {
                cmd.Parameters.Add("@StaffId", SqlDbType.Int).Value = staffId;
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read()) { openId = r.GetInt64(0); openAgeSeconds = r.GetInt32(1); }
                }
            }

            if (openId != null)
            {
                if (openAgeSeconds < DebounceSeconds)
                {
                    return Result(AttendanceOutcome.Duplicate, name, closedExpired);
                }

                using (var cmd = new SqlCommand(
                    "UPDATE dbo.Attendance SET LeftAtUtc = SYSUTCDATETIME(), LeftReason = 'scan' " +
                    "WHERE AttendanceId = @Id AND LeftAtUtc IS NULL", c, tx))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = openId.Value;
                    cmd.ExecuteNonQuery();
                }
                return Result(AttendanceOutcome.Out, name, closedExpired);
            }

            // Outside: ignore a tap right after leaving (card bounce), otherwise open a visit.
            using (var cmd = new SqlCommand(
                "SELECT MIN(DATEDIFF(SECOND, LeftAtUtc, SYSUTCDATETIME())) FROM dbo.Attendance " +
                "WHERE StaffId = @StaffId AND LeftAtUtc >= DATEADD(SECOND, -@Debounce, SYSUTCDATETIME())", c, tx))
            {
                cmd.Parameters.Add("@StaffId", SqlDbType.Int).Value = staffId;
                cmd.Parameters.Add("@Debounce", SqlDbType.Int).Value = DebounceSeconds;
                if (!(cmd.ExecuteScalar() is DBNull))
                {
                    return Result(AttendanceOutcome.Duplicate, name, closedExpired);
                }
            }

            var deviceId = EnsureDevice(c, tx, officeId);
            using (var cmd = new SqlCommand(
                "INSERT INTO dbo.Attendance (StaffId, OfficeId, DeviceId) VALUES (@StaffId, @OfficeId, @DeviceId)", c, tx))
            {
                cmd.Parameters.Add("@StaffId", SqlDbType.Int).Value = staffId;
                cmd.Parameters.Add("@OfficeId", SqlDbType.Int).Value = officeId;
                cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = deviceId;
                cmd.ExecuteNonQuery();
            }
            return Result(AttendanceOutcome.In, name, closedExpired);
        }

        private static AttendanceResult Result(AttendanceOutcome outcome, string name, bool closedExpired)
        {
            return new AttendanceResult { Outcome = outcome, StaffName = name, ClosedExpiredVisit = closedExpired };
        }

        // The serial protocol carries no chip id, so the USB reader is one device row per office.
        private static int EnsureDevice(SqlConnection c, SqlTransaction tx, int officeId)
        {
            using (var cmd = new SqlCommand(
                "DECLARE @Chip VARCHAR(32) = 'USB-OFFICE-' + CAST(@OfficeId AS VARCHAR(10)); " +
                "IF NOT EXISTS (SELECT 1 FROM dbo.Devices WITH (UPDLOCK, HOLDLOCK) WHERE ChipId = @Chip) " +
                "  INSERT INTO dbo.Devices (ChipId, OfficeId, Name) VALUES (@Chip, @OfficeId, N'USB Okuyucu'); " +
                "SELECT DeviceId FROM dbo.Devices WHERE ChipId = @Chip", c, tx))
            {
                cmd.Parameters.Add("@OfficeId", SqlDbType.Int).Value = officeId;
                return (int)cmd.ExecuteScalar();
            }
        }

        private static readonly string ExpiredCloseSql =
            "UPDATE dbo.Attendance SET LeftAtUtc = DATEADD(HOUR, " + AutoCheckoutHours + ", EnteredAtUtc), " +
            "LeftReason = 'auto' WHERE LeftAtUtc IS NULL " +
            "AND EnteredAtUtc <= DATEADD(HOUR, -" + AutoCheckoutHours + ", SYSUTCDATETIME())";

        // Closes every overdue visit with the exit time = entry + 24h. One atomic UPDATE:
        // a visit can only be closed once, so running it twice or concurrently is harmless.
        public int CloseExpired()
        {
            using (var connection = Db.OpenConnection())
            using (var tx = connection.BeginTransaction())
            using (var cmd = new SqlCommand(ExpiredCloseSql, connection, tx))
            {
                try
                {
                    var count = cmd.ExecuteNonQuery();
                    tx.Commit();
                    return count;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public int CountInside()
        {
            using (var connection = Db.OpenConnection())
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Attendance WHERE LeftAtUtc IS NULL", connection))
            {
                return (int)cmd.ExecuteScalar();
            }
        }
    }
}
