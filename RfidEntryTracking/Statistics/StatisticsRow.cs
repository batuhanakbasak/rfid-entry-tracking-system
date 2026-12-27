namespace RfidEntryTracking.Statistics
{
    public class StatisticsRow
    {
        public int StaffId { get; set; }
        public string DisplayName { get; set; }
        public int OfficeId { get; set; }
        public string OfficeName { get; set; }

        /// <summary>Closed visits whose time is verified (card tap or admin correction).</summary>
        public int ClosedVisitCount { get; set; }

        /// <summary>Verified work time inside the range, in seconds.</summary>
        public long TotalSeconds { get; set; }

        /// <summary>AUTO_OUT visits: closed by the system, time not verified and not counted.</summary>
        public int IncompleteVisitCount { get; set; }

        /// <summary>Visits still open (person is inside).</summary>
        public int OpenVisitCount { get; set; }

        /// <summary>Time elapsed so far in open visits, in seconds. Shown separately from TotalSeconds.</summary>
        public long OpenSeconds { get; set; }
    }
}
