using System;
using System.Configuration;
using System.Data.SqlClient;

namespace RfidEntryTracking.Data
{
    public static class Db
    {
        private const string ConnectionName = "RfidEntryTracking";

        public static SqlConnection OpenConnection()
        {
            var setting = ConfigurationManager.ConnectionStrings[ConnectionName];
            if (setting == null)
            {
                throw new InvalidOperationException(
                    "Connection string '" + ConnectionName + "' not found in App.config.");
            }

            var connection = new SqlConnection(setting.ConnectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }
    }
}
