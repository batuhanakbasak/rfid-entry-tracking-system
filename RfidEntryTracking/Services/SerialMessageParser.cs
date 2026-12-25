using System;
using System.Collections.Generic;
using System.Text;

namespace RfidEntryTracking.Services
{
    // Pure protocol helpers: no SerialPort, so they can be tested without hardware.
    public class SerialMessageParser
    {
        public const string Hello = "HELLO";
        public const string Ready = "READY";
        public const string Known = "KNOWN";
        public const string UnknownCard = "UNKNOWN_CARD";
        public const string CardSaved = "CARD_SAVED";
        public const string ScanPrefix = "SCAN|";

        private const int MaxBufferLength = 1024;
        private readonly StringBuilder _buffer = new StringBuilder();

        // Adds raw received text and returns every line completed by it (LF, CRLF or CR).
        // An incomplete tail stays in the buffer until the rest arrives.
        public List<string> Feed(string chunk)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(chunk))
            {
                return lines;
            }

            foreach (var ch in chunk)
            {
                if (ch == '\n' || ch == '\r')
                {
                    if (_buffer.Length > 0)
                    {
                        var line = _buffer.ToString().Trim();
                        _buffer.Clear();
                        if (line.Length > 0)
                        {
                            lines.Add(line);
                        }
                    }
                }
                else if (_buffer.Length < MaxBufferLength)
                {
                    _buffer.Append(ch);
                }
                else
                {
                    _buffer.Clear(); // garbage without a line end: drop it
                }
            }

            return lines;
        }

        public void Reset()
        {
            _buffer.Clear();
        }

        public static bool IsReady(string line)
        {
            return string.Equals(line, Ready, StringComparison.Ordinal);
        }

        // "SCAN|a3 61 7f 0d" -> "A3617F0D". Accepts 4, 7 and 10 byte UIDs only.
        public static bool TryParseScan(string line, out string uid)
        {
            uid = null;
            if (line == null || !line.StartsWith(ScanPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            var normalized = NormalizeUid(line.Substring(ScanPrefix.Length));
            if (!IsValidUid(normalized))
            {
                return false;
            }

            uid = normalized;
            return true;
        }

        public static string NormalizeUid(string raw)
        {
            return (raw ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty)
                .Replace(":", string.Empty).Trim().ToUpperInvariant();
        }

        public static bool IsValidUid(string uid)
        {
            if (uid == null || (uid.Length != 8 && uid.Length != 14 && uid.Length != 20))
            {
                return false;
            }

            foreach (var ch in uid)
            {
                var isHex = (ch >= '0' && ch <= '9') || (ch >= 'A' && ch <= 'F');
                if (!isHex)
                {
                    return false;
                }
            }
            return true;
        }

        // Only the commands the firmware knows; anything else is rejected.
        public static bool IsAllowedCommand(string command)
        {
            return command == Hello || command == Known
                || command == UnknownCard || command == CardSaved;
        }
    }
}
