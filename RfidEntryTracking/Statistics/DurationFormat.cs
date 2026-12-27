namespace RfidEntryTracking.Statistics
{
    public static class DurationFormat
    {
        // 3725 seconds -> "1:02". Hours are not wrapped at 24 (a month of work is "160:00").
        public static string HoursMinutes(long seconds)
        {
            if (seconds < 0) { seconds = 0; }
            var totalMinutes = seconds / 60;
            return (totalMinutes / 60) + ":" + (totalMinutes % 60).ToString("00");
        }

        // "HH:mm" with two-digit hours (History grid).
        public static string HoursMinutesPadded(long seconds)
        {
            if (seconds < 0) { seconds = 0; }
            return (seconds / 3600).ToString("00") + ":" + ((seconds % 3600) / 60).ToString("00");
        }
    }
}
