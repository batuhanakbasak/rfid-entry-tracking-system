using System;

namespace RfidEntryTracking.Statistics
{
    // How a visit counts in the statistics.
    public enum VisitKind
    {
        Verified,    // closed by a card tap or corrected by an admin: counted as work time
        Unverified,  // AUTO_OUT: the system closed it after 24 h, time is NOT counted
        Inside       // still open: elapsed time is shown separately, not added to verified time
    }

    public class VisitDetail
    {
        public int StaffId { get; set; }
        public string DisplayName { get; set; }
        public string OfficeName { get; set; }
        public DateTime EnteredAtUtc { get; set; }
        public DateTime? LeftAtUtc { get; set; }
        public bool IsAutoClosed { get; set; }
        public bool IsManual { get; set; }
        public VisitKind Kind { get; set; }

        /// <summary>Seconds of this visit inside the range. Which total it belongs to depends on Kind.</summary>
        public long Seconds { get; set; }
    }
}
