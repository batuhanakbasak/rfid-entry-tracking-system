using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace RfidEntryTracking.Services
{
    // Tiny file logger: one file per day in %LocalAppData%\RfidEntryTracking\logs.
    // Line format:  2026-12-27 15:40:12.123 | ERROR | SerialDeviceService | message
    // Logging must never break the app, so every failure inside the logger is swallowed.
    // Passwords / connection-string secrets are masked before anything is written.
    public static class Logger
    {
        private const int KeepDays = 30;
        private const int MaxMessageLength = 600;

        private static readonly object Sync = new object();
        private static readonly Regex Secret = new Regex(
            @"(password|pwd)\s*=\s*[^;\s]*", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly string _directory = DefaultDirectory();
        private static bool _cleaned;

        public static void Info(string source, string message) { Write("INFO", source, message, null); }
        public static void Warn(string source, string message) { Write("WARN", source, message, null); }

        public static void Error(string source, string message, Exception ex = null)
        {
            Write("ERROR", source, message, ex);
        }

        private static string Mask(string text)
        {
            return Secret.Replace(text ?? string.Empty, "$1=***");
        }

        private static string DefaultDirectory()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RfidEntryTracking", "logs");
        }

        private static void Write(string level, string source, string message, Exception ex)
        {
            try
            {
                var text = message ?? string.Empty;
                if (ex != null) { text += " | " + ex.GetType().Name + ": " + ex.Message; }
                text = Mask(text).Replace("\r", " ").Replace("\n", " ");
                if (text.Length > MaxMessageLength) { text = text.Substring(0, MaxMessageLength) + "..."; }

                var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " | " + level + " | " + source + " | " + text
                           + Environment.NewLine;

                lock (Sync)
                {
                    System.IO.Directory.CreateDirectory(_directory);
                    File.AppendAllText(Path.Combine(_directory, "app-" + DateTime.Now.ToString("yyyyMMdd") + ".log"),
                        line, Encoding.UTF8);
                    if (!_cleaned) { _cleaned = true; DeleteOldFiles(); }
                }
            }
            catch (Exception)
            {
                // Disk full / no permission: the app keeps running without a log.
            }
        }

        private static void DeleteOldFiles()
        {
            foreach (var file in System.IO.Directory.GetFiles(_directory, "app-*.log"))
            {
                if (File.GetLastWriteTime(file) < DateTime.Now.AddDays(-KeepDays)) { File.Delete(file); }
            }
        }
    }
}
