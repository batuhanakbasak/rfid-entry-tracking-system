using System;

namespace RfidEntryTracking.Statistics
{
    public class VisitDetail
    {
        public int StaffId { get; set; }
        public string DisplayName { get; set; }
        public string OfficeName { get; set; }
        public DateTime EnteredAtUtc { get; set; }
        public DateTime? LeftAtUtc { get; set; }
        public bool IsAutoClosed { get; set; }

        /// <summary>Contribution of a closed visit to the range; 0 for an open visit.</summary>
        public long ContributionSeconds { get; set; }

        public bool IsOpen
        {
            get { return LeftAtUtc == null; }
        }
    }
}
