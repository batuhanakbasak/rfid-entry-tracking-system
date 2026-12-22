namespace RfidEntryTracking.Statistics
{
    public class StatisticsRow
    {
        public int StaffId { get; set; }
        public string DisplayName { get; set; }
        public int OfficeId { get; set; }
        public string OfficeName { get; set; }
        public int ClosedVisitCount { get; set; }

        /// <summary>Yalnız kapanmış ziyaretlerin aralığa kesişen süresi.</summary>
        public long TotalSeconds { get; set; }

        public int OpenVisitCount { get; set; }

        public double TotalHours
        {
            get { return TotalSeconds / 3600.0; }
        }
    }
}
