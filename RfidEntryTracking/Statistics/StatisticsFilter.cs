using System;

namespace RfidEntryTracking.Statistics
{
    public class StatisticsFilter
    {
        public int? OfficeId { get; set; }
        public int? StaffId { get; set; }

        /// <summary>Aralık başlangıcı (dahil), UTC.</summary>
        public DateTime StartUtc { get; set; }

        /// <summary>Aralık sonu (hariç), UTC.</summary>
        public DateTime EndUtc { get; set; }
    }
}
