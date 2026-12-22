using System.Collections.Generic;

namespace RfidEntryTracking.Statistics
{
    public class StatisticsResult
    {
        public StatisticsResult(List<StatisticsRow> rows, List<VisitDetail> details)
        {
            Rows = rows;
            Details = details;
        }

        public List<StatisticsRow> Rows { get; private set; }
        public List<VisitDetail> Details { get; private set; }
    }
}
