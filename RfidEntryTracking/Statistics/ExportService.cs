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
            "StaffId", "Name", "Office", "ClosedVisitCount", "TotalSeconds", "TotalHours",
            "OpenVisitCount", "RangeStartUtc", "RangeEndUtc"
        };

        public Task WriteCsvAsync(IList<StatisticsRow> rows, StatisticsFilter filter, string outputPath)
        {
            return Task.Run(() => File.WriteAllText(outputPath, BuildCsv(rows, filter), new UTF8Encoding(true)));
        }

        public static string BuildCsv(IList<StatisticsRow> rows, StatisticsFilter filter)
        {
            var start = FormatUtc(filter.StartUtc);
            var end = FormatUtc(filter.EndUtc);
            var sb = new StringBuilder();

            sb.Append(string.Join(",", Header)).Append("\r\n");

            foreach (var row in rows)
            {
                sb.Append(row.StaffId.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(Escape(row.DisplayName)).Append(',')
                  .Append(Escape(row.OfficeName)).Append(',')
                  .Append(row.ClosedVisitCount.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(row.TotalSeconds.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(row.TotalHours.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                  .Append(row.OpenVisitCount.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(start).Append(',')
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
        public static string Escape(string value)
        {
            value = value ?? string.Empty;

            if (value.Length > 0 && "=+-@\t\r".IndexOf(value[0]) >= 0)
            {
                value = "'" + value;
            }

            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            {
                value = "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }
    }
}
