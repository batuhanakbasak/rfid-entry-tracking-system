using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using RfidEntryTracking.Statistics;

namespace RfidEntryTracking.Data
{
    public class StatisticsRepository
    {
        /// <summary>Returns every visit overlapping the range, including open visits.</summary>
        public List<VisitRecord> GetVisits(StatisticsFilter filter)
        {
            var visits = new List<VisitRecord>();

            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT a.AttendanceId, a.StaffId, s.FirstName, s.LastName, a.OfficeId, o.Name, " +
                "       a.EnteredAtUtc, a.LeftAtUtc, a.LeftReason " +
                "FROM dbo.Attendance a " +
                "JOIN dbo.Staff s ON s.StaffId = a.StaffId " +
                "JOIN dbo.Offices o ON o.OfficeId = a.OfficeId " +
                "WHERE a.EnteredAtUtc < @EndUtc " +
                "  AND (a.LeftAtUtc IS NULL OR a.LeftAtUtc > @StartUtc) " +
                "  AND (@OfficeId IS NULL OR a.OfficeId = @OfficeId) " +
                "  AND (@StaffId IS NULL OR a.StaffId = @StaffId) " +
                "ORDER BY s.LastName, s.FirstName, a.EnteredAtUtc", connection))
            {
                command.Parameters.Add("@StartUtc", System.Data.SqlDbType.DateTime2).Value = filter.StartUtc;
                command.Parameters.Add("@EndUtc", System.Data.SqlDbType.DateTime2).Value = filter.EndUtc;
                command.Parameters.Add("@OfficeId", System.Data.SqlDbType.Int).Value = (object)filter.OfficeId ?? DBNull.Value;
                command.Parameters.Add("@StaffId", System.Data.SqlDbType.Int).Value = (object)filter.StaffId ?? DBNull.Value;

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        visits.Add(new VisitRecord
                        {
                            AttendanceId = reader.GetInt64(0),
                            StaffId = reader.GetInt32(1),
                            DisplayName = reader.GetString(2) + " " + reader.GetString(3),
                            OfficeId = reader.GetInt32(4),
                            OfficeName = reader.GetString(5),
                            EnteredAtUtc = DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc),
                            LeftAtUtc = reader.IsDBNull(7)
                                ? (DateTime?)null
                                : DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc),
                            IsAutoClosed = !reader.IsDBNull(8) && reader.GetString(8) == "auto"
                        });
                    }
                }
            }

            return visits;
        }

        public List<StaffOption> GetStaffOptions()
        {
            var staff = new List<StaffOption>();

            using (var connection = Db.OpenConnection())
            using (var command = new SqlCommand(
                "SELECT StaffId, FirstName, LastName FROM dbo.Staff ORDER BY LastName, FirstName", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    staff.Add(new StaffOption
                    {
                        StaffId = reader.GetInt32(0),
                        DisplayName = reader.GetString(1) + " " + reader.GetString(2)
                    });
                }
            }

            return staff;
        }
    }
}
