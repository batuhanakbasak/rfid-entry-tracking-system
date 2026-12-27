using System;
using System.Threading;
using System.Threading.Tasks;
using RfidEntryTracking.Data;

namespace RfidEntryTracking.Services
{
    public enum AppMode { Attendance, Enrollment }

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
    //
    // Enrollment ("Read Card" on the Cards tab):
    //  - waits at most the timeout (30 s), then falls back to Attendance on its own;
    //  - hands over the FIRST card only; later cards are ignored until Read Card is pressed again;
    //  - never writes attendance: while enrolling, a tap only fills the UID box.
    public sealed class AppCoordinator
    {
        private const string Source = "AppCoordinator";
        public const int DefaultEnrollmentTimeoutMs = 30 * 1000;

        private static readonly Lazy<AppCoordinator> LazyInstance =
            new Lazy<AppCoordinator>(() => new AppCoordinator());

        public static AppCoordinator Instance { get { return LazyInstance.Value; } }

        private readonly object _sync = new object();
        private readonly SerialDeviceService _serial = SerialDeviceService.Instance;
        private readonly CardService _cardService = new CardService();
        private readonly AttendanceService _attendance = new AttendanceService();
        private AppMode _mode = AppMode.Attendance;
        private bool _enrollmentCardTaken;
        private int _enrollmentId;          // identifies one Read Card session, so a stale timer does nothing
        private Timer _enrollmentTimer;
        private int _busy;
        private bool _started;

        private AppCoordinator()
        {
        }

        public event EventHandler<ScanResultEventArgs> ScanProcessed;   // Attendance result
        public event EventHandler<string> EnrollmentCardRead;           // UID for the form
        public event EventHandler<EventArgs> EnrollmentTimedOut;        // waited too long, back to Attendance
        public event EventHandler<EventArgs> AttendanceChanged;         // visits opened/closed (scan or auto)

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

        // Starts a new Read Card session: a previous one (and its timer) is replaced.
        public void BeginEnrollment()
        {
            lock (_sync)
            {
                StopEnrollmentTimer();
                _mode = AppMode.Enrollment;
                _enrollmentCardTaken = false;
                var id = ++_enrollmentId;
                _enrollmentTimer = new Timer(_ => EnrollmentExpired(id), null, DefaultEnrollmentTimeoutMs, Timeout.Infinite);
            }
        }

        // Back to normal attendance (Add/Update/Clear, tab change, form closed, cancel).
        public void EndEnrollment()
        {
            lock (_sync)
            {
                StopEnrollmentTimer();
                _mode = AppMode.Attendance;
                _enrollmentCardTaken = false;
            }
        }

        private void EnrollmentExpired(int id)
        {
            lock (_sync)
            {
                if (id != _enrollmentId || _mode != AppMode.Enrollment) { return; }
                StopEnrollmentTimer();
                _mode = AppMode.Attendance;
                _enrollmentCardTaken = false;
            }
            Logger.Info(Source, "Enrollment timed out; back to attendance mode.");
            Notify(EnrollmentTimedOut, EventArgs.Empty);
        }

        private void StopEnrollmentTimer()
        {
            var timer = _enrollmentTimer;
            _enrollmentTimer = null;
            if (timer != null) { timer.Dispose(); }
        }

        // Public so it can be exercised without hardware.
        public void HandleCardScanned(string uid)
        {
            bool enrolling;
            lock (_sync)
            {
                enrolling = _mode == AppMode.Enrollment;
                if (enrolling)
                {
                    if (_enrollmentCardTaken) { return; } // a second card must not overwrite the first
                    _enrollmentCardTaken = true;
                }
            }

            if (enrolling)
            {
                Notify(EnrollmentCardRead, uid); // no verification, no SQL write
                return;
            }

            // Drop scans that arrive while the previous one is still being checked.
            if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0) { return; }
            Task.Run(() => ProcessAttendanceScan(uid));
        }

        private void ProcessAttendanceScan(string uid)
        {
            try
            {
                string staffName = null;
                var result = CardVerification.Error;
                AttendanceResult attendance = null;
                try
                {
                    result = _cardService.Verify(uid, out staffName);
                    if (result == CardVerification.Known)
                    {
                        attendance = _attendance.Record(uid);
                    }
                }
                catch (Exception ex)
                {
                    // Database offline or any unexpected failure: nothing was recorded,
                    // so no success message may reach the device.
                    result = CardVerification.Error;
                    attendance = null;
                    Logger.Error(Source, "Scan could not be processed (UID " + uid + ")", ex);
                }

                LogRejection(uid, result, staffName);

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
            catch (Exception ex)
            {
                Logger.Error(Source, "Unexpected error while handling a scan", ex);
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        }

        private static void LogRejection(string uid, CardVerification result, string staffName)
        {
            if (result == CardVerification.Unknown)
            {
                Logger.Warn(Source, "Rejected: unknown card " + uid);
            }
            else if (result == CardVerification.Inactive)
            {
                Logger.Warn(Source, "Rejected: inactive card or staff, card " + uid + " (" + staffName + ")");
            }
        }

        public int CountInside()
        {
            return _attendance.CountInside();
        }

        // A subscriber that throws must not break the scan thread.
        private void Notify<T>(EventHandler<T> handler, T args)
        {
            if (handler == null) { return; }
            try { handler(this, args); }
            catch (Exception ex) { Logger.Error(Source, "An event subscriber threw an exception", ex); }
        }
    }
}
