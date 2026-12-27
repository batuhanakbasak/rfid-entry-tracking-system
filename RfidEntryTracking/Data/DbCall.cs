using System;
using System.Data.SqlClient;
using RfidEntryTracking.Services;

namespace RfidEntryTracking.Data
{
    // Runs a database action for the screens: a failed database never crashes the app,
    // it becomes a message for the user (and a line in the log file).
    public static class DbCall
    {
        private const int SqlInvalidColumn = 207;
        private const int SqlInvalidObject = 208;

        // Returns null on success, otherwise the text to show the user.
        // A SqlException matching isSpecial gets specialMessage instead of the generic text.
        public static string Run(Action action, string failPrefix,
            Func<SqlException, bool> isSpecial = null, string specialMessage = null)
        {
            try
            {
                action();
                return null;
            }
            catch (SqlException ex) when (isSpecial != null && isSpecial(ex))
            {
                return specialMessage;
            }
            catch (SqlException ex)
            {
                Logger.Error("Database", failPrefix.Trim(), ex);
                var hint = ex.Number == SqlInvalidColumn || ex.Number == SqlInvalidObject
                    ? "\n\nThe database schema looks outdated. Apply the scripts in database/migrations (see docs/setup.md)."
                    : string.Empty;
                return failPrefix + ex.Message + hint;
            }
            catch (InvalidOperationException ex)
            {
                Logger.Error("Database", failPrefix.Trim(), ex);
                return failPrefix + ex.Message;
            }
        }
    }
}
