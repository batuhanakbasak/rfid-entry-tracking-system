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

            return Task.Run(() => Calculate(_repository.GetVisits(filter), filter, DateTime.UtcNow));
        }

        public Task<List<StaffOption>> GetStaffOptionsAsync()
        {
            return Task.Run(() => _repository.GetStaffOptions());
        }

        /// <summary>
        /// Charts, tables and CSV all use the single result of this method. Each visit is clipped to
        /// [StartUtc, EndUtc) and counted by kind:
        ///   Verified   - closed by a card tap or corrected by an admin  -> TotalSeconds
        ///   Unverified - AUTO_OUT (system closed it after 24 h)         -> only counted, no time
        ///   Inside     - still open; elapsed time up to nowUtc           -> OpenSeconds (separate)
        /// </summary>
        public static StatisticsResult Calculate(IEnumerable<VisitRecord> visits, StatisticsFilter filter, DateTime nowUtc)
        {
            var list = visits.ToList();

            var details = list.Select(v => new VisitDetail
            {
                StaffId = v.StaffId,
                DisplayName = v.DisplayName,
                OfficeName = v.OfficeName,
                EnteredAtUtc = v.EnteredAtUtc,
                LeftAtUtc = v.LeftAtUtc,
                IsAutoClosed = v.IsAutoClosed,
                IsManual = v.IsManual,
                Kind = KindOf(v),
                Seconds = SecondsInRange(v, filter, nowUtc)
            }).ToList();

            var rows = list
                .GroupBy(v => new { v.StaffId, v.OfficeId })
                .Select(g =>
                {
                    var verified = g.Where(v => KindOf(v) == VisitKind.Verified).ToList();
                    var inside = g.Where(v => KindOf(v) == VisitKind.Inside).ToList();
                    return new StatisticsRow
                    {
                        StaffId = g.Key.StaffId,
                        DisplayName = g.First().DisplayName,
                        OfficeId = g.Key.OfficeId,
                        OfficeName = g.First().OfficeName,
                        ClosedVisitCount = verified.Count,
                        TotalSeconds = verified.Sum(v => SecondsInRange(v, filter, nowUtc)),
                        IncompleteVisitCount = g.Count(v => KindOf(v) == VisitKind.Unverified),
                        OpenVisitCount = inside.Count,
                        OpenSeconds = inside.Sum(v => SecondsInRange(v, filter, nowUtc))
                    };
                })
                .OrderBy(r => r.DisplayName)
                .ThenBy(r => r.OfficeName)
                .ToList();

            return new StatisticsResult(rows, details);
        }

        private static VisitKind KindOf(VisitRecord visit)
        {
            if (!visit.LeftAtUtc.HasValue) { return VisitKind.Inside; }
            return visit.IsAutoClosed ? VisitKind.Unverified : VisitKind.Verified;
        }

        // Part of the visit that falls inside [StartUtc, EndUtc). An open visit lasts until "now".
        private static long SecondsInRange(VisitRecord visit, StatisticsFilter filter, DateTime nowUtc)
        {
            var end = visit.LeftAtUtc ?? nowUtc;
            var from = visit.EnteredAtUtc > filter.StartUtc ? visit.EnteredAtUtc : filter.StartUtc;
            var to = end < filter.EndUtc ? end : filter.EndUtc;
            return to > from ? (long)(to - from).TotalSeconds : 0;
        }
    }
}
