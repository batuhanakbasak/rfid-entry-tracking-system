using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace RfidEntryTracking.Data
{
    public enum HistoryExit { Any, Rfid, Manual, AutoOut, Inside }

    // What the History tab asks for. Dates are LOCAL calendar days, both included.
    public class HistoryFilter
    {
        public DateTime FromDay { get; set; }
        public DateTime ToDay { get; set; }
        public string NameContains { get; set; }
        public int? OfficeId { get; set; }
        public HistoryExit Exit { get; set; }
    }

    // One row of dbo.Attendance as the History tab shows it.
    public class HistoryRecord
    {
        public long AttendanceId { get; set; }
        public int StaffId { get; set; }
        public string FullName { get; set; }
        public string OfficeName { get; set; }
        public DateTime EnteredAtUtc { get; set; }
        public DateTime? LeftAtUtc { get; set; }
        public string LeftReason { get; set; }   // scan | manual | auto | null (open)
        public bool EnteredManually { get; set; }   // an admin recorded the entry (migration 004)

        public bool IsInside { get { return LeftAtUtc == null; } }
        public bool IsAutoOut { get { return LeftReason == RecordStatus.LeftAuto; } }
        public bool IsManual { get { return LeftReason == RecordStatus.LeftManual; } }

        // RFID / MANUAL / AUTO_OUT; empty while the person is still inside.
        public string ExitType
        {
            get { return IsInside ? "" : IsAutoOut ? "AUTO_OUT" : IsManual ? "MANUAL" : "RFID"; }
        }

        // RFID or MANUAL (an admin recorded the entry).
        public string EntryType { get { return EnteredManually ? "MANUAL" : "RFID"; } }

        // Inside / Completed / Completed (manual) / Unverified (AUTO_OUT visits are never counted as work time).
        public string Status
        {
            get { return IsInside ? "Inside" : IsAutoOut ? "Unverified" : IsManual || EnteredManually ? "Completed (manual)" : "Completed"; }
        }

        public DateTime EnteredLocal { get { return EnteredAtUtc.ToLocalTime(); } }
        public DateTime? LeftLocal { get { return LeftAtUtc == null ? (DateTime?)null : LeftAtUtc.Value.ToLocalTime(); } }

        // Time spent inside; for an open visit it is the time so far.
        public long Seconds(DateTime nowUtc)
        {
            var end = LeftAtUtc ?? nowUtc;
            return Math.Max(0, (long)(end - EnteredAtUtc).TotalSeconds);
        }
    }

    public class HistoryResult
    {
        public List<HistoryRecord> Records = new List<HistoryRecord>();
        public bool Truncated;
    }

    // Read-only view of dbo.Attendance. It never writes: corrections are made in Management > Review.
    public class HistoryRepository
    {
        public const int MaxRows = 1000;

        public HistoryResult Search(HistoryFilter filter)
        {
            var result = new HistoryResult();
            var fromUtc = DateTime.SpecifyKind(filter.FromDay.Date, DateTimeKind.Local).ToUniversalTime();
            var toUtc = DateTime.SpecifyKind(filter.ToDay.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();

            // Migration 004 adds EnteredManually; History keeps working on a database that does not have it yet.
            bool hasManualColumn;
            using (var connection = Db.OpenConnection())
            using (var probe = new SqlCommand("SELECT COL_LENGTH(N'dbo.Attendance', N'EnteredManually')", connection))
            {
                var length = probe.ExecuteScalar();
                hasManualColumn = length != null && !(length is DBNull);
            }
            var manualColumn = hasManualColumn ? "a.EnteredManually" : "CAST(0 AS BIT)";

            var sql = "SELECT TOP (" + (MaxRows + 1).ToString(CultureInfo.InvariantCulture) + ") " +
                "a.AttendanceId, a.StaffId, s.FirstName, s.LastName, o.Name, a.EnteredAtUtc, a.LeftAtUtc, a.LeftReason, " +
                manualColumn + " " +
                "FROM dbo.Attendance a " +
                "JOIN dbo.Staff s ON s.StaffId = a.StaffId " +
                "JOIN dbo.Offices o ON o.OfficeId = a.OfficeId " +
                "WHERE a.EnteredAtUtc >= @From AND a.EnteredAtUtc < @To";

            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand())
            {
                command.Connection = connection;
                command.Parameters.Add("@From", SqlDbType.DateTime2).Value = fromUtc;
                command.Parameters.Add("@To", SqlDbType.DateTime2).Value = toUtc;

                var name = (filter.NameContains ?? "").Trim();
                if (name.Length > 0)
                {
                    sql += " AND (s.FirstName + N' ' + s.LastName) LIKE @Name ESCAPE N'\\'";
                    command.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = "%" + EscapeLike(name) + "%";
                }
                if (filter.OfficeId.HasValue)
                {
                    sql += " AND a.OfficeId = @OfficeId";
                    command.Parameters.AddWithValue("@OfficeId", filter.OfficeId.Value);
                }
                switch (filter.Exit)
                {
                    case HistoryExit.Rfid: sql += " AND a.LeftReason = 'scan'"; break;
                    case HistoryExit.Manual: sql += " AND a.LeftReason = 'manual'"; break;
                    case HistoryExit.AutoOut: sql += " AND a.LeftReason = 'auto'"; break;
                    case HistoryExit.Inside: sql += " AND a.LeftAtUtc IS NULL"; break;
                }
                command.CommandText = sql + " ORDER BY a.EnteredAtUtc DESC, a.AttendanceId DESC";

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (result.Records.Count == MaxRows) { result.Truncated = true; break; }
                        result.Records.Add(new HistoryRecord
                        {
                            AttendanceId = reader.GetInt64(0),
                            StaffId = reader.GetInt32(1),
                            FullName = reader.GetString(2) + " " + reader.GetString(3),
                            OfficeName = reader.GetString(4),
                            EnteredAtUtc = DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc),
                            LeftAtUtc = reader.IsDBNull(6) ? (DateTime?)null : DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc),
                            LeftReason = reader.IsDBNull(7) ? null : reader.GetString(7),
                            EnteredManually = reader.GetBoolean(8)
                        });
                    }
                }
            }
            return result;
        }

        private static string EscapeLike(string text)
        {
            return text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
        }
    }

    // One line of the History grid: either a day heading or a visit.
    public class HistoryRow
    {
        public bool IsHeader;
        public string HeaderText;
        public HistoryRecord Record;
    }

    public static class HistoryGrouping
    {
        // Records must already be newest first. Output: a heading per local day, then that day's visits.
        public static List<HistoryRow> Build(IList<HistoryRecord> records, DateTime todayLocal)
        {
            var rows = new List<HistoryRow>();
            var day = DateTime.MinValue;
            var headerIndex = -1;
            var count = 0;
            foreach (var record in records)
            {
                var current = record.EnteredLocal.Date;
                if (headerIndex < 0 || current != day)
                {
                    if (headerIndex >= 0) { rows[headerIndex].HeaderText = Heading(day, count, todayLocal); }
                    day = current;
                    count = 0;
                    headerIndex = rows.Count;
                    rows.Add(new HistoryRow { IsHeader = true });
                }
                rows.Add(new HistoryRow { Record = record });
                count++;
            }
            if (headerIndex >= 0) { rows[headerIndex].HeaderText = Heading(day, count, todayLocal); }
            return rows;
        }

        private static string Heading(DateTime day, int count, DateTime todayLocal)
        {
            var label = day.ToString("yyyy-MM-dd  dddd", CultureInfo.InvariantCulture);
            if (day == todayLocal.Date) { label += "  (today)"; }
            else if (day == todayLocal.Date.AddDays(-1)) { label += "  (yesterday)"; }
            return label + "  -  " + count + (count == 1 ? " visit" : " visits");
        }
    }
}
