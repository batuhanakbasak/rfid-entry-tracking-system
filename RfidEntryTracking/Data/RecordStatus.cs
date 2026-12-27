namespace RfidEntryTracking.Data
{
    // The two status values stored in the database, plus their display text.
    public static class RecordStatus
    {
        public const string Active = "active";
        public const string Inactive = "inactive";

        // Attendance.LeftReason values.
        public const string LeftAuto = "auto";
        public const string LeftManual = "manual";

        public static string FromFlag(bool active)
        {
            return active ? Active : Inactive;
        }

        public static string ToText(string status)
        {
            return status == Active ? "Active" : "Inactive";
        }
    }
}
