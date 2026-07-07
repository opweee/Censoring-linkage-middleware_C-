using System;

namespace MarkingBridge.Models
{
    public static class SignalConstants
    {
        public const string OK = "OK";
        public const string NG = "NG";
        public const string NONE = "--";
        public const string START = "START";
        public const string TRUE = "TRUE";
    }

    public class SignalState
    {
        private readonly object _lock = new();
        private bool _inCycle;
        private string _tcpStatus = SignalConstants.NONE;
        private string _serialStatus = SignalConstants.NONE;
        private string _lastSerialOut = SignalConstants.NONE;
        private string _lastTcpFwd = SignalConstants.NONE;

        public bool InCycle
        {
            get { lock (_lock) return _inCycle; }
        }

        public string TcpStatus
        {
            get { lock (_lock) return _tcpStatus; }
        }

        public string SerialStatus
        {
            get { lock (_lock) return _serialStatus; }
        }

        public string LastSerialOut
        {
            get { lock (_lock) return _lastSerialOut; }
        }

        public string LastTcpFwd
        {
            get { lock (_lock) return _lastTcpFwd; }
        }

        public void StartCycle()
        {
            lock (_lock)
            {
                _inCycle = true;
                _tcpStatus = SignalConstants.NONE;
                _serialStatus = SignalConstants.START;
                _lastSerialOut = SignalConstants.NONE;
                _lastTcpFwd = SignalConstants.NONE;
            }
        }

        public void Reset()
        {
            lock (_lock)
            {
                _inCycle = false;
                _tcpStatus = SignalConstants.NONE;
                _serialStatus = SignalConstants.NONE;
                _lastSerialOut = SignalConstants.NONE;
                _lastTcpFwd = SignalConstants.NONE;
            }
        }

        public bool SetTcpTrue()
        {
            lock (_lock)
            {
                if (!_inCycle) return false;
                _tcpStatus = SignalConstants.TRUE;
                return true;
            }
        }

        public bool SetSerialOk()
        {
            lock (_lock)
            {
                if (!_inCycle) return false;
                _serialStatus = SignalConstants.OK;
                return true;
            }
        }

        public bool SetSerialNg()
        {
            lock (_lock)
            {
                if (!_inCycle) return false;
                _serialStatus = SignalConstants.NG;
                return true;
            }
        }

        public void SetSerialOutputDone()
        {
            lock (_lock)
            {
                _lastSerialOut = SignalConstants.TRUE;
            }
        }

        public bool CanSendSerialOutput()
        {
            lock (_lock)
            {
                return _inCycle && _lastSerialOut != SignalConstants.TRUE;
            }
        }

        public void MarkSerialOutputSent()
        {
            lock (_lock)
            {
                _lastSerialOut = SignalConstants.TRUE;
            }
        }

        public void SetTcpForward(string result)
        {
            lock (_lock)
            {
                _lastTcpFwd = result;
            }
        }

        public SignalSnapshot GetSnapshot()
        {
            lock (_lock)
            {
                return new SignalSnapshot
                {
                    InCycle = _inCycle,
                    TcpStatus = _tcpStatus,
                    SerialStatus = _serialStatus,
                    LastSerialOut = _lastSerialOut,
                    LastTcpFwd = _lastTcpFwd
                };
            }
        }
    }

    public class SignalSnapshot
    {
        public bool InCycle { get; init; }
        public string TcpStatus { get; init; } = "";
        public string SerialStatus { get; init; } = "";
        public string LastSerialOut { get; init; } = "";
        public string LastTcpFwd { get; init; } = "";
    }
}
