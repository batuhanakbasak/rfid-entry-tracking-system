using System;
using System.Data.SqlClient;
using RfidEntryTracking.Services;

namespace RfidEntryTracking.Data
{
    // Simple start-up check: does the database have every migration this version of the program needs?
    // It never changes the database. The schema is installed by database\setup_database.ps1.
    public static class SchemaCheck
    {
        // The newest migration this program needs (see database\migrations). Raise it when a migration is added.
        public const int RequiredVersion = 4;

        // Returns null when the schema is current, or when the database cannot be reached at all
        // (the Login screen reports that case). Otherwise returns the warning to show the user.
        // The problem is also written to the log file. Never throws.
        public static string Run()
        {
            try
            {
                int? current = null;
                using (var connection = Db.OpenConnection())
                {
                    // Two statements: the table name is only resolved when the table exists.
                    using (var exists = new SqlCommand("SELECT OBJECT_ID(N'dbo.SchemaVersions', N'U')", connection))
                    {
                        var id = exists.ExecuteScalar();
                        if (id != null && !(id is DBNull))
                        {
                            using (var max = new SqlCommand("SELECT MAX(Version) FROM dbo.SchemaVersions", connection))
                            {
                                var value = max.ExecuteScalar();
                                if (value != null && !(value is DBNull)) { current = Convert.ToInt32(value); }
                            }
                        }
                    }
                }

                if (current.HasValue && current.Value >= RequiredVersion) { return null; }

                var found = current ?? 0;
                Logger.Error("SchemaCheck", "Database schema is outdated: version " + found + ", required " + RequiredVersion + ".");
                return BuildMessage(found);
            }
            catch (Exception ex)
            {
                Logger.Warn("SchemaCheck", "Schema check skipped, the database could not be read: " + ex.Message);
                return null;
            }
        }

        internal static string BuildMessage(int found)
        {
            var nl = Environment.NewLine;
            if (found <= 0)
            {
                return "The database has not been set up yet (no schema version found)." + nl + nl +
                       "Run database\\setup_database.ps1 (see docs\\setup.md), then restart the application.";
            }

            var missing = found < 3
                ? "Close Visit, correcting AUTO_OUT visits in Management > Review, and Add Entry"
                : "Add Entry";
            return "The database schema is out of date (version " + found + ", required " + RequiredVersion + ")." + nl + nl +
                   "These features will not work until the missing migrations are applied: " + missing + "." + nl + nl +
                   "Run database\\setup_database.ps1 (see docs\\setup.md), then restart the application.";
        }
    }
}
