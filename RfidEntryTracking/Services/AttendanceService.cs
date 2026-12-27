using System;
using System.Data.SqlClient;
using System.Threading;
using RfidEntryTracking.Data;

namespace RfidEntryTracking.Services
{
    // Entry/exit on card tap + the background 24h auto checkout.
    public class AttendanceService : IDisposable
    {
        private const string Source = "AttendanceService";
        private const int CheckIntervalMs = 60 * 1000;

        private readonly AttendanceRepository _repository = new AttendanceRepository();
        private Timer _timer;
        private int _running;
        private bool _databaseWasDown;

        // Raised (on a pool thread) when auto checkout closed visits, with the count.
        public event EventHandler<int> AutoCheckedOut;

        public AttendanceResult Record(string uid)
        {
            return _repository.Record(uid);
        }

        public int CountInside()
        {
            return _repository.CountInside();
        }

        // Runs once right away (visits that expired while the app was closed), then every minute.
        public void StartAutoCheckout()
        {
            if (_timer != null) { return; }
            _timer = new Timer(_ => RunAutoCheckout(), null, 0, CheckIntervalMs);
        }

        public void RunAutoCheckout()
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0) { return; }
            try
            {
                var closed = _repository.CloseExpired();
                if (_databaseWasDown)
                {
                    _databaseWasDown = false;
                    Logger.Info(Source, "Database is reachable again; auto checkout resumed.");
                }
                if (closed > 0)
                {
                    Logger.Info(Source, closed + " visit(s) closed automatically (AUTO_OUT, 24 h).");
                    var handler = AutoCheckedOut;
                    if (handler != null) { handler(this, closed); }
                }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                // Database offline: try again at the next tick. Log once, not every minute.
                if (!_databaseWasDown)
                {
                    _databaseWasDown = true;
                    Logger.Error(Source, "Auto checkout cannot reach the database; retrying every minute", ex);
                }
            }
            finally
            {
                Interlocked.Exchange(ref _running, 0);
            }
        }

        public void Dispose()
        {
            var timer = _timer;
            _timer = null;
            if (timer != null) { timer.Dispose(); }
        }
    }
}
