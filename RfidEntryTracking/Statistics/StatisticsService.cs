using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RfidEntryTracking.Data;

namespace RfidEntryTracking.Statistics
{
    public class StatisticsService
    {
        private readonly StatisticsRepository _repository;

        public StatisticsService()
            : this(new StatisticsRepository())
        {
        }

        public StatisticsService(StatisticsRepository repository)
        {
            _repository = repository;
        }

        public Task<StatisticsResult> GetSummaryAsync(StatisticsFilter filter)
        {
            if (filter == null)
            {
                throw new ArgumentNullException("filter");
            }

            if (filter.EndUtc <= filter.StartUtc)
            {
                throw new ArgumentException("The end must be after the start.", "filter");
            }

            return Task.Run(() => Calculate(_repository.GetVisits(filter), filter));
        }

        public Task<List<StaffOption>> GetStaffOptionsAsync()
        {
            return Task.Run(() => _repository.GetStaffOptions());
        }

        /// <summary>
        /// Charts, tables and CSV all use the single result of this method. A closed visit is
        /// clipped to [StartUtc, EndUtc); open visits are only counted, not added to the time.
        /// </summary>
        public static StatisticsResult Calculate(IEnumerable<VisitRecord> visits, StatisticsFilter filter)
        {
            var details = new List<VisitDetail>();

            foreach (var visit in visits)
            {
                long seconds = 0;
                if (visit.LeftAtUtc.HasValue)
                {
                    var from = visit.EnteredAtUtc > filter.StartUtc ? visit.EnteredAtUtc : filter.StartUtc;
                    var to = visit.LeftAtUtc.Value < filter.EndUtc ? visit.LeftAtUtc.Value : filter.EndUtc;
                    if (to > from)
                    {
                        seconds = (long)(to - from).TotalSeconds;
                    }
                }

                details.Add(new VisitDetail
                {
                    StaffId = visit.StaffId,
                    DisplayName = visit.DisplayName,
                    OfficeName = visit.OfficeName,
                    EnteredAtUtc = visit.EnteredAtUtc,
                    LeftAtUtc = visit.LeftAtUtc,
                    IsAutoClosed = visit.IsAutoClosed,
                    ContributionSeconds = seconds
                });
            }

            var rows = visits
                .GroupBy(v => new { v.StaffId, v.OfficeId })
                .Select(g =>
                {
                    var first = g.First();
                    var staffId = g.Key.StaffId;
                    var officeName = first.OfficeName;
                    var groupDetails = details.Where(d => d.StaffId == staffId && d.OfficeName == officeName).ToList();

                    return new StatisticsRow
                    {
                        StaffId = staffId,
                        DisplayName = first.DisplayName,
                        OfficeId = g.Key.OfficeId,
                        OfficeName = officeName,
                        ClosedVisitCount = g.Count(v => v.LeftAtUtc.HasValue),
                        TotalSeconds = groupDetails.Sum(d => d.ContributionSeconds),
                        OpenVisitCount = g.Count(v => !v.LeftAtUtc.HasValue)
                    };
                })
                .OrderBy(r => r.DisplayName)
                .ThenBy(r => r.OfficeName)
                .ToList();

            return new StatisticsResult(rows, details);
        }
    }
}
