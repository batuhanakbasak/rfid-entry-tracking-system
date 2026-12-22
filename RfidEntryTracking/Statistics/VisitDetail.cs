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

        /// <summary>Kapanmış ziyaretin aralığa katkısı; açık ziyaret için 0.</summary>
        public long ContributionSeconds { get; set; }

        public bool IsOpen
        {
            get { return LeftAtUtc == null; }
        }
    }
}
