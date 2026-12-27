using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace RfidEntryTracking.Data
{
    // A person who is inside right now (open visit).
    public class InsideVisit
    {
        public long AttendanceId { get; set; }
        public int StaffId { get; set; }
        public string FullName { get; set; }
        public string OfficeName { get; set; }
        public DateTime EnteredAtUtc { get; set; }

        public string EnteredLocal
        {
            get { return EnteredAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"); }
        }

        // Computed on every read, so repainting the grid shows the live elapsed time.
        public string TimeInside
        {
            get { return Statistics.DurationFormat.HoursMinutes((long)(DateTime.UtcNow - EnteredAtUtc).TotalSeconds); }
        }
    }

    // A visit the system closed by itself after 24 h (AUTO_OUT). Its time is not verified.
    public class ReviewVisit
    {
        public long AttendanceId { get; set; }
        public string FullName { get; set; }
        public string OfficeName { get; set; }
        public DateTime EnteredAtUtc { get; set; }
        public DateTime LeftAtUtc { get; set; }

        public string EnteredLocal { get { return EnteredAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"); } }
        public string AutoExitLocal { get { return LeftAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"); } }
    }

    // Admin-side operations on visits: who is inside, manual close, correcting AUTO_OUT visits.
    // Nothing is ever deleted: every change writes a row to dbo.AttendanceAudit in the same transaction.
    public class VisitRepository
    {
        public const int MaxNoteLength = 200;

        public List<InsideVisit> GetInside()
        {
            var list = new List<InsideVisit>();
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT a.AttendanceId, a.StaffId, s.FirstName, s.LastName, o.Name, a.EnteredAtUtc " +
                "FROM dbo.Attendance a " +
                "JOIN dbo.Staff s ON s.StaffId = a.StaffId " +
                "JOIN dbo.Offices o ON o.OfficeId = a.OfficeId " +
                "WHERE a.LeftAtUtc IS NULL ORDER BY a.EnteredAtUtc", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    list.Add(new InsideVisit
                    {
                        AttendanceId = reader.GetInt64(0),
                        StaffId = reader.GetInt32(1),
                        FullName = reader.GetString(2) + " " + reader.GetString(3),
                        OfficeName = reader.GetString(4),
                        EnteredAtUtc = DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc)
                    });
                }
            }
            return list;
        }

        public List<ReviewVisit> GetNeedingReview()
        {
            var list = new List<ReviewVisit>();
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT TOP (500) a.AttendanceId, s.FirstName, s.LastName, o.Name, a.EnteredAtUtc, a.LeftAtUtc " +
                "FROM dbo.Attendance a " +
                "JOIN dbo.Staff s ON s.StaffId = a.StaffId " +
                "JOIN dbo.Offices o ON o.OfficeId = a.OfficeId " +
                "WHERE a.LeftReason = 'auto' ORDER BY a.EnteredAtUtc DESC", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    list.Add(new ReviewVisit
                    {
                        AttendanceId = reader.GetInt64(0),
                        FullName = reader.GetString(1) + " " + reader.GetString(2),
                        OfficeName = reader.GetString(3),
                        EnteredAtUtc = DateTime.SpecifyKind(reader.GetDateTime(4), DateTimeKind.Utc),
                        LeftAtUtc = DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc)
                    });
                }
            }
            return list;
        }

        // Closes an open visit (manual_close) or corrects an AUTO_OUT visit (correct_auto).
        // Visits closed by a card tap, or already corrected, cannot be changed.
        // Throws InvalidOperationException with a readable message for rule violations.
        public void CloseManually(long attendanceId, DateTime leftAtUtc, string note, int adminId)
        {
            note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (note != null && note.Length > MaxNoteLength) { note = note.Substring(0, MaxNoteLength); }

            using (var connection = Db.OpenConnection())
            using (var tx = connection.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    DateTime entered;
                    DateTime? oldLeft;
                    string oldReason;
                    // UPDLOCK: the auto-checkout job and a second admin wait for this transaction.
                    using (var read = new SqlCommand(
                        "SELECT EnteredAtUtc, LeftAtUtc, LeftReason, SYSUTCDATETIME() " +
                        "FROM dbo.Attendance WITH (UPDLOCK, ROWLOCK) WHERE AttendanceId = @Id", connection, tx))
                    {
                        read.Parameters.Add("@Id", SqlDbType.BigInt).Value = attendanceId;
                        using (var r = read.ExecuteReader())
                        {
                            if (!r.Read()) { throw new InvalidOperationException("Visit not found. The list may be out of date."); }
                            entered = r.GetDateTime(0);
                            oldLeft = r.IsDBNull(1) ? (DateTime?)null : r.GetDateTime(1);
                            oldReason = r.IsDBNull(2) ? null : r.GetString(2);
                            var serverNow = r.GetDateTime(3);

                            if (leftAtUtc < entered)
                            {
                                throw new InvalidOperationException("The exit time cannot be before the entry time.");
                            }
                            if (leftAtUtc > serverNow.AddMinutes(1))
                            {
                                throw new InvalidOperationException("The exit time cannot be in the future.");
                            }
                        }
                    }

                    string action;
                    if (oldLeft == null) { action = "manual_close"; }
                    else if (oldReason == "auto") { action = "correct_auto"; }
                    else { throw new InvalidOperationException("Only open or AUTO_OUT visits can be changed."); }

                    using (var update = new SqlCommand(
                        "UPDATE dbo.Attendance SET LeftAtUtc = @Left, LeftReason = 'manual', Note = @Note, " +
                        "ClosedByAdminId = @Admin WHERE AttendanceId = @Id", connection, tx))
                    {
                        update.Parameters.Add("@Left", SqlDbType.DateTime2).Value = leftAtUtc;
                        update.Parameters.Add("@Note", SqlDbType.NVarChar, MaxNoteLength).Value = (object)note ?? DBNull.Value;
                        update.Parameters.Add("@Admin", SqlDbType.Int).Value = adminId;
                        update.Parameters.Add("@Id", SqlDbType.BigInt).Value = attendanceId;
                        update.ExecuteNonQuery();
                    }

                    using (var audit = new SqlCommand(
                        "INSERT INTO dbo.AttendanceAudit " +
                        "(AttendanceId, AdminId, Action, OldLeftAtUtc, OldLeftReason, NewLeftAtUtc, NewLeftReason, Note) " +
                        "VALUES (@Id, @Admin, @Action, @OldLeft, @OldReason, @NewLeft, 'manual', @Note)", connection, tx))
                    {
                        audit.Parameters.Add("@Id", SqlDbType.BigInt).Value = attendanceId;
                        audit.Parameters.Add("@Admin", SqlDbType.Int).Value = adminId;
                        audit.Parameters.Add("@Action", SqlDbType.VarChar, 16).Value = action;
                        audit.Parameters.Add("@OldLeft", SqlDbType.DateTime2).Value = (object)oldLeft ?? DBNull.Value;
                        audit.Parameters.Add("@OldReason", SqlDbType.VarChar, 8).Value = (object)oldReason ?? DBNull.Value;
                        audit.Parameters.Add("@NewLeft", SqlDbType.DateTime2).Value = leftAtUtc;
                        audit.Parameters.Add("@Note", SqlDbType.NVarChar, MaxNoteLength).Value = (object)note ?? DBNull.Value;
                        audit.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        // Staff an admin may record a manual entry for: active person in an active office.
        public List<StaffOption> GetStaffForManualEntry()
        {
            var list = new List<StaffOption>();
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT s.StaffId, s.FirstName, s.LastName, o.Name FROM dbo.Staff s " +
                "JOIN dbo.Offices o ON o.OfficeId = s.OfficeId " +
                "WHERE s.Status = 'active' AND o.Status = 'active' ORDER BY s.FirstName, s.LastName, s.StaffId", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    list.Add(new StaffOption
                    {
                        StaffId = reader.GetInt32(0),
                        DisplayName = reader.GetString(1) + " " + reader.GetString(2) + "  (" + reader.GetString(3) + ", #" + reader.GetInt32(0) + ")"
                    });
                }
            }
            return list;
        }

        // Records a visit for someone who forgot to tap in. With leftAtUtc == null the person is
        // inside from enteredAtUtc on (a later tap closes it); with an exit time the visit is complete
        // (LeftReason 'manual'). The visit may not overlap another visit of the same person.
        // Written together with an AttendanceAudit row (action manual_entry). Returns the new AttendanceId.
        // Throws InvalidOperationException with a readable message for rule violations.
        public long AddManualEntry(int staffId, DateTime enteredAtUtc, DateTime? leftAtUtc, string note, int adminId)
        {
            note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (note != null && note.Length > MaxNoteLength) { note = note.Substring(0, MaxNoteLength); }

            using (var connection = Db.OpenConnection())
            using (var tx = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int officeId;
                    DateTime serverNow;
                    using (var read = new SqlCommand(
                        "SELECT s.OfficeId, s.Status, o.Status, SYSUTCDATETIME() FROM dbo.Staff s " +
                        "JOIN dbo.Offices o ON o.OfficeId = s.OfficeId WHERE s.StaffId = @Staff", connection, tx))
                    {
                        read.Parameters.Add("@Staff", SqlDbType.Int).Value = staffId;
                        using (var r = read.ExecuteReader())
                        {
                            if (!r.Read()) { throw new InvalidOperationException("Staff member not found."); }
                            officeId = r.GetInt32(0);
                            if (r.GetString(1) != RecordStatus.Active || r.GetString(2) != RecordStatus.Active)
                            {
                                throw new InvalidOperationException("The staff member or the office is inactive.");
                            }
                            serverNow = r.GetDateTime(3);
                        }
                    }

                    if (enteredAtUtc > serverNow.AddMinutes(1))
                    {
                        throw new InvalidOperationException("The entry time cannot be in the future.");
                    }
                    if (leftAtUtc.HasValue)
                    {
                        if (leftAtUtc.Value <= enteredAtUtc)
                        {
                            throw new InvalidOperationException("The exit time must be after the entry time.");
                        }
                        if (leftAtUtc.Value > serverNow.AddMinutes(1))
                        {
                            throw new InvalidOperationException("The exit time cannot be in the future.");
                        }
                    }

                    // Any visit of this person that overlaps [entered, left) (open visits last until now and beyond).
                    using (var overlap = new SqlCommand(
                        "SELECT COUNT(*) FROM dbo.Attendance WITH (UPDLOCK, HOLDLOCK) WHERE StaffId = @Staff " +
                        "AND EnteredAtUtc < @End AND (LeftAtUtc IS NULL OR LeftAtUtc > @Start)", connection, tx))
                    {
                        overlap.Parameters.Add("@Staff", SqlDbType.Int).Value = staffId;
                        overlap.Parameters.Add("@Start", SqlDbType.DateTime2).Value = enteredAtUtc;
                        overlap.Parameters.Add("@End", SqlDbType.DateTime2).Value = (object)leftAtUtc ?? new DateTime(9999, 12, 31);
                        if ((int)overlap.ExecuteScalar() > 0)
                        {
                            throw new InvalidOperationException(
                                "This person already has a visit that overlaps this time (or is inside right now). Close or correct that visit first.");
                        }
                    }

                    var deviceId = EnsureManualDevice(connection, tx, officeId);
                    long attendanceId;
                    using (var insert = new SqlCommand(
                        "INSERT INTO dbo.Attendance (StaffId, OfficeId, DeviceId, EnteredAtUtc, LeftAtUtc, LeftReason, " +
                        "Note, ClosedByAdminId, EnteredManually) OUTPUT INSERTED.AttendanceId " +
                        "VALUES (@Staff, @Office, @Device, @Entered, @Left, @Reason, @Note, @Closer, 1)", connection, tx))
                    {
                        insert.Parameters.Add("@Staff", SqlDbType.Int).Value = staffId;
                        insert.Parameters.Add("@Office", SqlDbType.Int).Value = officeId;
                        insert.Parameters.Add("@Device", SqlDbType.Int).Value = deviceId;
                        insert.Parameters.Add("@Entered", SqlDbType.DateTime2).Value = enteredAtUtc;
                        insert.Parameters.Add("@Left", SqlDbType.DateTime2).Value = (object)leftAtUtc ?? DBNull.Value;
                        insert.Parameters.Add("@Reason", SqlDbType.VarChar, 8).Value = leftAtUtc.HasValue ? (object)RecordStatus.LeftManual : DBNull.Value;
                        insert.Parameters.Add("@Note", SqlDbType.NVarChar, MaxNoteLength).Value = (object)note ?? DBNull.Value;
                        insert.Parameters.Add("@Closer", SqlDbType.Int).Value = leftAtUtc.HasValue ? (object)adminId : DBNull.Value;
                        attendanceId = (long)insert.ExecuteScalar();
                    }

                    using (var audit = new SqlCommand(
                        "INSERT INTO dbo.AttendanceAudit " +
                        "(AttendanceId, AdminId, Action, NewEnteredAtUtc, NewLeftAtUtc, NewLeftReason, Note) " +
                        "VALUES (@Id, @Admin, 'manual_entry', @Entered, @Left, @Reason, @Note)", connection, tx))
                    {
                        audit.Parameters.Add("@Id", SqlDbType.BigInt).Value = attendanceId;
                        audit.Parameters.Add("@Admin", SqlDbType.Int).Value = adminId;
                        audit.Parameters.Add("@Entered", SqlDbType.DateTime2).Value = enteredAtUtc;
                        audit.Parameters.Add("@Left", SqlDbType.DateTime2).Value = (object)leftAtUtc ?? DBNull.Value;
                        audit.Parameters.Add("@Reason", SqlDbType.VarChar, 8).Value = leftAtUtc.HasValue ? (object)RecordStatus.LeftManual : DBNull.Value;
                        audit.Parameters.Add("@Note", SqlDbType.NVarChar, MaxNoteLength).Value = (object)note ?? DBNull.Value;
                        audit.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return attendanceId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        // Attendance rows need a device; manual entries use one "Manual entry" pseudo device per office.
        private static int EnsureManualDevice(SqlConnection connection, SqlTransaction tx, int officeId)
        {
            using (var command = new SqlCommand(
                "IF NOT EXISTS (SELECT 1 FROM dbo.Devices WITH (UPDLOCK, HOLDLOCK) WHERE ChipId = @Chip) " +
                "  INSERT INTO dbo.Devices (ChipId, OfficeId, Name) VALUES (@Chip, @Office, N'Manual entry'); " +
                "SELECT DeviceId FROM dbo.Devices WHERE ChipId = @Chip", connection, tx))
            {
                command.Parameters.Add("@Chip", SqlDbType.VarChar, 32).Value = "MANUAL-" + officeId;
                command.Parameters.Add("@Office", SqlDbType.Int).Value = officeId;
                return (int)command.ExecuteScalar();
            }
        }

        // For the "deactivate" warnings: how many people are inside right now.
        public int CountOpenForStaff(int staffId)
        {
            return CountOpen("a.StaffId = @Id", staffId);
        }

        public int CountOpenForOffice(int officeId)
        {
            return CountOpen("a.OfficeId = @Id", officeId);
        }

        private static int CountOpen(string condition, int id)
        {
            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.Attendance a WHERE a.LeftAtUtc IS NULL AND " + condition, connection))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                return (int)command.ExecuteScalar();
            }
        }
    }
}
