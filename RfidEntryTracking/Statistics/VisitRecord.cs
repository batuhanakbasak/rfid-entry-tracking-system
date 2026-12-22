using System;

namespace RfidEntryTracking.Statistics
{
    /// <summary>A dbo.Attendance row with the related names.</summary>
    public class VisitRecord
    {
        public long AttendanceId { get; set; }
        public int StaffId { get; set; }
        public string DisplayName { get; set; }
        public int OfficeId { get; set; }
        public string OfficeName { get; set; }
        public DateTime EnteredAtUtc { get; set; }
        public DateTime? LeftAtUtc { get; set; }
    }
}
