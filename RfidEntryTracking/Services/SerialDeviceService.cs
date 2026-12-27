using System;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RfidEntryTracking.Services
{
    // The one and only owner of the SerialPort. Forms use Instance and never open a port.
    // Events are raised on background threads: forms must marshal with BeginInvoke.
    public sealed class SerialDeviceService : IDisposable
    {
        private const string Source = "SerialDeviceService";
        private const int BaudRate = 9600;
        private const int ReadyTimeoutMs = 8000;   // ESP8266 may reboot when the port opens
        private const int HelloIntervalMs = 700;

        private static readonly Lazy<SerialDeviceService> LazyInstance =
            new Lazy<SerialDeviceService>(() => new SerialDeviceService());

        public static SerialDeviceService Instance { get { return LazyInstance.Value; } }

        private readonly object _sync = new object();
        private readonly SerialMessageParser _parser = new SerialMessageParser();
        private SerialPort _port;
        private TaskCompletionSource<bool> _readySignal;
        private Timer _presenceTimer;
        private bool _connecting;
        private bool _isConnected;
        private string _connectedPort;

        private SerialDeviceService() { }

        public event EventHandler<string> CardScanned;                // UID
        public event EventHandler<bool> ConnectionStateChanged;       // true = connected
        public event EventHandler<string> SerialError;                // text

        public bool IsConnected { get { lock (_sync) { return _isConnected; } } }
        public string ConnectedPort { get { lock (_sync) { return _connectedPort; } } }

        public string[] GetAvailablePorts()
        {
            try
            {
                return SerialPort.GetPortNames().OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray();
            }
            catch (Exception ex)
            {
                Logger.Error(Source, "Could not list COM ports", ex);
                return new string[0];
            }
        }

        // Opens the port, sends HELLO until READY arrives. Connected only after READY.
        public async Task<bool> ConnectAsync(string portName)
        {
            if (string.IsNullOrWhiteSpace(portName))
            {
                RaiseError("No COM port selected.");
                return false;
            }

            lock (_sync)
            {
                if (_connecting || _isConnected)
                {
                    return false;
                }
                _connecting = true;
            }

            SerialPort port = null;
            try
            {
                port = new SerialPort(portName, BaudRate, Parity.None, 8, StopBits.One)
                {
                    Handshake = Handshake.None,
                    Encoding = Encoding.ASCII,
                    ReadTimeout = 500,
                    WriteTimeout = 1000
                };

                _parser.Reset();
                var signal = new TaskCompletionSource<bool>();
                lock (_sync)
                {
                    _readySignal = signal;
                    _port = port;
                }

                port.DataReceived += OnDataReceived;
                port.ErrorReceived += OnErrorReceived;
                await Task.Run(() => port.Open()).ConfigureAwait(false);

                var deadline = Environment.TickCount + ReadyTimeoutMs;
                while (!signal.Task.IsCompleted && unchecked(deadline - Environment.TickCount) > 0)
                {
                    WriteLine(port, SerialMessageParser.Hello);
                    await Task.WhenAny(signal.Task, Task.Delay(HelloIntervalMs)).ConfigureAwait(false);
                }

                if (!signal.Task.IsCompleted)
                {
                    throw new TimeoutException("No READY reply from the device.");
                }

                lock (_sync)
                {
                    _isConnected = true;
                    _connectedPort = portName;
                    _connecting = false;
                    _readySignal = null;
                    // One timer at a time: a leftover one from an earlier connection is disposed here.
                    if (_presenceTimer != null) { _presenceTimer.Dispose(); }
                    _presenceTimer = new Timer(CheckPortPresent, null, 1000, 1000);
                }
                Logger.Info(Source, "Connected to " + portName);
                RaiseState(true);
                return true;
            }
            catch (Exception ex)
            {
                CloseQuietly(port);
                lock (_sync)
                {
                    _port = null;
                    _readySignal = null;
                    _connecting = false;
                }
                RaiseError(ex.Message);
                return false;
            }
        }

        public void Disconnect()
        {
            bool wasConnected;
            SerialPort port;
            Timer timer;
            lock (_sync)
            {
                wasConnected = _isConnected;
                port = _port;
                timer = _presenceTimer;
                _port = null;
                _presenceTimer = null;
                _isConnected = false;
                _connectedPort = null;
                _connecting = false;
            }

            if (timer != null) { timer.Dispose(); }
            CloseQuietly(port);
            if (wasConnected)
            {
                Logger.Info(Source, "Disconnected");
                RaiseState(false);
            }
        }

        // Sends one protocol command (KNOWN, UNKNOWN_CARD, CARD_SAVED). False on failure.
        public bool SendCommand(string command)
        {
            if (!SerialMessageParser.IsAllowedCommand(command))
            {
                RaiseError("Unsupported command: " + command);
                return false;
            }

            SerialPort port;
            lock (_sync)
            {
                if (!_isConnected) { return false; }
                port = _port;
            }

            try
            {
                WriteLine(port, command);
                return true;
            }
            catch (Exception ex)
            {
                RaiseError(ex.Message);
                FailConnection();
                return false;
            }
        }

        public void Dispose()
        {
            Disconnect();
        }

        private static void WriteLine(SerialPort port, string text)
        {
            port.Write(text + "\n");
        }

        private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                var port = (SerialPort)sender;
                var text = port.ReadExisting();
                foreach (var line in _parser.Feed(text))
                {
                    HandleLine(line);
                }
            }
            catch (Exception ex)
            {
                // This runs on a SerialPort thread: an unhandled exception here would end the process.
                RaiseError(ex.Message);
                FailConnection();
            }
        }

        private void HandleLine(string line)
        {
            if (SerialMessageParser.IsReady(line))
            {
                TaskCompletionSource<bool> signal;
                lock (_sync) { signal = _readySignal; }
                if (signal != null) { signal.TrySetResult(true); }
                return;
            }

            string uid;
            if (IsConnected && SerialMessageParser.TryParseScan(line, out uid))
            {
                Raise(CardScanned, uid);
            }
        }

        private void OnErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            RaiseError("Serial port error: " + e.EventType);
        }

        // Unplugging USB does not always raise an event, so check the port list.
        private void CheckPortPresent(object state)
        {
            var name = ConnectedPort;
            if (name != null && !GetAvailablePorts().Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                RaiseError(name + " connection lost.");
                FailConnection();
            }
        }

        // Never close the port on the DataReceived thread (can deadlock): hop to the pool.
        private void FailConnection()
        {
            Task.Run(() => Disconnect());
        }

        private void CloseQuietly(SerialPort port)
        {
            if (port == null) { return; }
            try
            {
                port.DataReceived -= OnDataReceived;
                port.ErrorReceived -= OnErrorReceived;
                if (port.IsOpen) { port.Close(); }
            }
            catch (Exception ex) { Logger.Warn(Source, "Closing the port failed (device probably unplugged): " + ex.Message); }
            finally
            {
                try { port.Dispose(); } catch (Exception ex) { Logger.Warn(Source, "Disposing the port failed: " + ex.Message); }
            }
        }

        private void RaiseState(bool connected) { Raise(ConnectionStateChanged, connected); }
        private void RaiseError(string text)
        {
            Logger.Error(Source, text);
            Raise(SerialError, text);
        }

        // A subscriber that throws must not take the reader thread down.
        private void Raise<T>(EventHandler<T> handler, T args)
        {
            if (handler == null) { return; }
            try { handler(this, args); }
            catch (Exception ex) { Logger.Error(Source, "An event subscriber threw an exception", ex); }
        }
    }
}
