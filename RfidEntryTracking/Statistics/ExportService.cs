using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace RfidEntryTracking.Statistics
{
    public class ExportService
    {
        private static readonly string[] Header =
        {
            "StaffId", "Name", "Office", "VerifiedVisitCount", "VerifiedSeconds", "VerifiedHHmm",
            "IncompleteAutoOutCount", "InsideNowCount", "InsideSoFarSeconds", "InsideSoFarHHmm",
            "RangeStartUtc", "RangeEndUtc"
        };

        public Task WriteCsvAsync(IList<StatisticsRow> rows, StatisticsFilter filter, string outputPath)
        {
            return Task.Run(() => File.WriteAllText(outputPath, BuildCsv(rows, filter), new UTF8Encoding(true)));
        }

        public static string BuildCsv(IList<StatisticsRow> rows, StatisticsFilter filter)
        {
            return BuildCsv(rows, filter, CultureInfo.CurrentCulture);
        }

        /// <summary>
        /// Excel splits columns on the system list separator (";" for Turkish, "," for English),
        /// so the separator follows the given culture. Times are written as seconds and as H:mm.
        /// Verified = card tap or admin correction; AUTO_OUT visits are only counted, not timed;
        /// "inside so far" is the elapsed time of people who are still inside.
        /// </summary>
        public static string BuildCsv(IList<StatisticsRow> rows, StatisticsFilter filter, CultureInfo culture)
        {
            var sep = culture.TextInfo.ListSeparator;
            var start = FormatUtc(filter.StartUtc);
            var end = FormatUtc(filter.EndUtc);
            var sb = new StringBuilder();

            sb.Append(string.Join(sep, Header)).Append("\r\n");

            foreach (var row in rows)
            {
                sb.Append(row.StaffId.ToString(CultureInfo.InvariantCulture)).Append(sep)
                  .Append(Escape(row.DisplayName, sep)).Append(sep)
                  .Append(Escape(row.OfficeName, sep)).Append(sep)
                  .Append(row.ClosedVisitCount.ToString(CultureInfo.InvariantCulture)).Append(sep)
                  .Append(row.TotalSeconds.ToString(CultureInfo.InvariantCulture)).Append(sep)
                  .Append(DurationFormat.HoursMinutes(row.TotalSeconds)).Append(sep)
                  .Append(row.IncompleteVisitCount.ToString(CultureInfo.InvariantCulture)).Append(sep)
                  .Append(row.OpenVisitCount.ToString(CultureInfo.InvariantCulture)).Append(sep)
                  .Append(row.OpenSeconds.ToString(CultureInfo.InvariantCulture)).Append(sep)
                  .Append(DurationFormat.HoursMinutes(row.OpenSeconds)).Append(sep)
                  .Append(start).Append(sep)
                  .Append(end).Append("\r\n");
            }

            return sb.ToString();
        }

        /// <summary>ISO 8601, UTC (the Z suffix marks the time zone).</summary>
        private static string FormatUtc(DateTime utc)
        {
            return DateTime.SpecifyKind(utc, DateTimeKind.Utc)
                .ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Text starting with =, +, -, @ (or tab/CR) would be read as a formula by spreadsheet
        /// programs, so a single quote is prepended; the value is then quoted per RFC 4180.
        /// </summary>
        public static string Escape(string value, string separator)
        {
            value = value ?? string.Empty;

            if (value.Length > 0 && "=+-@\t\r".IndexOf(value[0]) >= 0)
            {
                value = "'" + value;
            }

            if (value.IndexOf(separator, StringComparison.Ordinal) >= 0
                || value.IndexOfAny(new[] { '"', '\r', '\n' }) >= 0)
            {
                value = "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }
    }
}
