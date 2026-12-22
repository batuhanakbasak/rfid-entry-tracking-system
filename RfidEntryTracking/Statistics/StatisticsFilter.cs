using System;

namespace RfidEntryTracking.Statistics
{
    public class StatisticsFilter
    {
        public int? OfficeId { get; set; }
        public int? StaffId { get; set; }

        /// <summary>Range start (inclusive), UTC.</summary>
        public DateTime StartUtc { get; set; }

        /// <summary>Range end (exclusive), UTC.</summary>
        public DateTime EndUtc { get; set; }
    }
}
