using System;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using RfidEntryTracking.Data;

namespace RfidEntryTracking.Services
{
    public enum AppMode { Attendance, Enrollment, Paused }

    public class ScanResultEventArgs : EventArgs
    {
        public string Uid { get; set; }
        public CardVerification Result { get; set; }
        public string StaffName { get; set; }
        public AttendanceResult Attendance { get; set; } // set when the card was known
        public DateTime TimeLocal { get; set; }
    }

    // The only subscriber of SerialDeviceService.CardScanned, so one scan is handled once.
    // Modes live here only; the Arduino never hears about them.
    public sealed class AppCoordinator
    {
        private static readonly Lazy<AppCoordinator> LazyInstance =
            new Lazy<AppCoordinator>(() => new AppCoordinator());

        public static AppCoordinator Instance { get { return LazyInstance.Value; } }

        private readonly object _sync = new object();
        private readonly SerialDeviceService _serial = SerialDeviceService.Instance;
        private readonly CardService _cardService = new CardService();
        private readonly AttendanceService _attendance = new AttendanceService();
        private AppMode _mode = AppMode.Attendance;
        private AppMode _previousMode = AppMode.Attendance;
        private int _busy;
        private bool _started;

        private AppCoordinator() { }

        public event EventHandler<ScanResultEventArgs> ScanProcessed;   // Attendance result
        public event EventHandler<string> EnrollmentCardRead;           // UID for the form
        public event EventHandler<AppMode> ModeChanged;
        public event EventHandler AttendanceChanged;                    // visits opened/closed (scan or auto)

        public AppMode Mode { get { lock (_sync) { return _mode; } } }

        public void Start()
        {
            lock (_sync)
            {
                if (_started) { return; }
                _started = true;
            }
            _serial.CardScanned += (s, uid) => HandleCardScanned(uid);
            _attendance.AutoCheckedOut += (s, count) => Notify(AttendanceChanged, EventArgs.Empty);
            _attendance.StartAutoCheckout();
        }

        public void SetMode(AppMode mode)
        {
            lock (_sync)
            {
                if (_mode == mode) { return; }
                _previousMode = _mode;
                _mode = mode;
            }
            Notify(ModeChanged, mode);
        }

        public void BeginEnrollment() { SetMode(AppMode.Enrollment); }

        // Back to whatever mode was active before enrollment started.
        public void EndEnrollment()
        {
            AppMode back;
            lock (_sync)
            {
                if (_mode != AppMode.Enrollment) { return; }
                back = _previousMode == AppMode.Enrollment ? AppMode.Attendance : _previousMode;
            }
            SetMode(back);
        }

        // Public so it can be exercised without hardware.
        public void HandleCardScanned(string uid)
        {
            AppMode mode = Mode;
            if (mode == AppMode.Paused) { return; }

            if (mode == AppMode.Enrollment)
            {
                Notify(EnrollmentCardRead, uid); // no verification, no SQL write
                return;
            }

            // Drop scans that arrive while the previous one is still being checked.
            if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0) { return; }
            Task.Run(() =>
            {
                try
                {
                    string staffName;
                    var result = _cardService.Verify(uid, out staffName);
                    AttendanceResult attendance = null;
                    if (result == CardVerification.Known)
                    {
                        try { attendance = _attendance.Record(uid); }
                        catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                        {
                            result = CardVerification.Error; // not recorded: no success message to the device
                        }
                    }

                    var command = CardService.CommandFor(result);
                    if (command != null) { _serial.SendCommand(command); }
                    Notify(ScanProcessed, new ScanResultEventArgs
                    {
                        Uid = uid, Result = result, StaffName = staffName,
                        Attendance = attendance, TimeLocal = DateTime.Now
                    });
                    if (attendance != null && attendance.Outcome != AttendanceOutcome.Duplicate)
                    {
                        Notify(AttendanceChanged, EventArgs.Empty);
                    }
                }
                finally
                {
                    Interlocked.Exchange(ref _busy, 0);
                }
            });
        }

        public int CountInside()
        {
            return _attendance.CountInside();
        }

        private void Notify(EventHandler handler, EventArgs args)
        {
            if (handler == null) { return; }
            try { handler(this, args); } catch (Exception) { }
        }

        private void Notify<T>(EventHandler<T> handler, T args)
        {
            if (handler == null) { return; }
            try { handler(this, args); } catch (Exception) { }
        }
    }
}
