using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using MarkingBridge.Models;
using MarkingBridge.Services;

namespace MarkingBridge.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly SignalState _signalState;
        private readonly Statistics _stats;
        private readonly LogService _logService;
        private readonly Channel<string> _eventChannel;
        private readonly Dispatcher _dispatcher;
        private readonly DispatcherTimer _uiTimer;

        private AppConfig _config;
        private SerialReaderService _serialReader;
        private HttpPollerService _httpPoller;
        private TcpForwarderService _tcpForwarder;
        private SignalProcessorService _processor;

        private readonly ObservableCollection<LogEntryViewModel> _logs;
        private bool _simPanelVisible = true;
        private int _maxLogLines = 500;

        // Signal state
        private bool _inCycle;
        private string _tcpStatus = SignalConstants.NONE;
        private string _serialStatus = SignalConstants.NONE;
        private string _lastSerialOut = SignalConstants.NONE;
        private string _lastTcpFwd = SignalConstants.NONE;

        // Stats
        private int _okCount;
        private int _ngCount;
        private int _totalCount;
        private double _rate;
        private double _rateBarWidth;

        // UI text
        private string _tcpDisplayText = "等待中";
        private Brush _tcpDisplayBrush = new SolidColorBrush(Colors.Gray);
        private string _serialDisplayText = "等待中";
        private Brush _serialDisplayBrush = new SolidColorBrush(Colors.Gray);
        private string _serialOutText = "未发送";
        private Brush _serialOutBrush = new SolidColorBrush(Colors.Gray);
        private string _tcpFwdText = "未发送";
        private Brush _tcpFwdBrush = new SolidColorBrush(Colors.Gray);
        private string _resultText = "等待开始信号";
        private Brush _resultBrush = new SolidColorBrush(Colors.Gray);
        private Brush _resultBgBrush = new SolidColorBrush(Colors.White);
        private string _statusText = "就绪";
        private string _clockText = "";

        public event PropertyChangedEventHandler? PropertyChanged;

        public MainViewModel(AppConfig config)
        {
            _config = config;
            _logs = new ObservableCollection<LogEntryViewModel>();
            _dispatcher = Application.Current.Dispatcher;
            _signalState = new SignalState();
            _stats = new Statistics();
            _logService = new LogService("signal_log.csv");
            _eventChannel = Channel.CreateUnbounded<string>();

            _tcpForwarder = new TcpForwarderService(_config.TcpOutput);
            _serialReader = new SerialReaderService(_signalState, _config.Serial, _eventChannel, _logService);
            _httpPoller = new HttpPollerService(_signalState, _config.HttpInput, _eventChannel, _logService);
            _processor = new SignalProcessorService(_signalState, _serialReader, _tcpForwarder, _stats, _logService, _eventChannel);

            _logService.LogAdded += OnLogAdded;

            _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _uiTimer.Tick += OnUiTick;
            _uiTimer.Start();

            StartServices();
        }

        #region Properties

        public bool InCycle { get => _inCycle; private set { _inCycle = value; OnPropertyChanged(); } }
        public string TcpStatus { get => _tcpStatus; private set { _tcpStatus = value; OnPropertyChanged(); } }
        public string SerialStatus { get => _serialStatus; private set { _serialStatus = value; OnPropertyChanged(); } }
        public string LastSerialOut { get => _lastSerialOut; private set { _lastSerialOut = value; OnPropertyChanged(); } }
        public string LastTcpFwd { get => _lastTcpFwd; private set { _lastTcpFwd = value; OnPropertyChanged(); } }
        public int OkCount { get => _okCount; private set { _okCount = value; OnPropertyChanged(); } }
        public int NgCount { get => _ngCount; private set { _ngCount = value; OnPropertyChanged(); } }
        public int TotalCount { get => _totalCount; private set { _totalCount = value; OnPropertyChanged(); } }
        public double Rate { get => _rate; private set { _rate = value; OnPropertyChanged(); } }
        public double RateBarWidth { get => _rateBarWidth; private set { _rateBarWidth = value; OnPropertyChanged(); } }
        public string TcpDisplayText { get => _tcpDisplayText; private set { _tcpDisplayText = value; OnPropertyChanged(); } }
        public Brush TcpDisplayBrush { get => _tcpDisplayBrush; private set { _tcpDisplayBrush = value; OnPropertyChanged(); } }
        public string SerialDisplayText { get => _serialDisplayText; private set { _serialDisplayText = value; OnPropertyChanged(); } }
        public Brush SerialDisplayBrush { get => _serialDisplayBrush; private set { _serialDisplayBrush = value; OnPropertyChanged(); } }
        public string SerialOutText { get => _serialOutText; private set { _serialOutText = value; OnPropertyChanged(); } }
        public Brush SerialOutBrush { get => _serialOutBrush; private set { _serialOutBrush = value; OnPropertyChanged(); } }
        public string TcpFwdText { get => _tcpFwdText; private set { _tcpFwdText = value; OnPropertyChanged(); } }
        public Brush TcpFwdBrush { get => _tcpFwdBrush; private set { _tcpFwdBrush = value; OnPropertyChanged(); } }
        public string ResultText { get => _resultText; private set { _resultText = value; OnPropertyChanged(); } }
        public Brush ResultBrush { get => _resultBrush; private set { _resultBrush = value; OnPropertyChanged(); } }
        public Brush ResultBgBrush { get => _resultBgBrush; private set { _resultBgBrush = value; OnPropertyChanged(); } }
        public string StatusText { get => _statusText; private set { _statusText = value; OnPropertyChanged(); } }
        public string ClockText { get => _clockText; private set { _clockText = value; OnPropertyChanged(); } }
        public ObservableCollection<LogEntryViewModel> Logs => _logs;
        public bool SimPanelVisible { get => _simPanelVisible; set { _simPanelVisible = value; OnPropertyChanged(); } }

        // Config display strings
        public string ConfigTcpTarget => $"{_config.TcpOutput.Host}:{_config.TcpOutput.Port}";
        public string ConfigHttpUrl => _config.HttpInput.Url;
        public string ConfigSerialPort => $"{_config.Serial.Port}@{_config.Serial.BaudRate}";
        public string WindowTitle => _config.Appearance.WindowTitle;

        #endregion

        private void StartServices()
        {
            _serialReader.Start();
            _httpPoller.Start();
            _processor.Start();
        }

        public AppConfig GetConfig() => _config;

        public void ReloadConfig(AppConfig newConfig)
        {
            // Stop existing services
            _processor.Stop();
            _serialReader.Stop();
            _httpPoller.Stop();

            _config = newConfig;

            // Update UI-bound properties from new config
            SimPanelVisible = _config.Appearance.ShowSimPanel;
            _maxLogLines = _config.Appearance.MaxLogLines;

            // Config display strings
            OnPropertyChanged(nameof(ConfigTcpTarget));
            OnPropertyChanged(nameof(ConfigHttpUrl));
            OnPropertyChanged(nameof(ConfigSerialPort));
            OnPropertyChanged(nameof(WindowTitle));

            // Recreate with new config
            _tcpForwarder = new TcpForwarderService(_config.TcpOutput);
            _serialReader = new SerialReaderService(_signalState, _config.Serial, _eventChannel, _logService);
            _httpPoller = new HttpPollerService(_signalState, _config.HttpInput, _eventChannel, _logService);
            _processor = new SignalProcessorService(_signalState, _serialReader, _tcpForwarder, _stats, _logService, _eventChannel);

            // Reset signal state
            _signalState.Reset();
            // Actually, we need a reset method on SignalState

            StartServices();
            _logService.Log("[系统] 配置已更新, 服务已重启", "系统");
        }

        private void OnLogAdded(LogEntry entry)
        {
            _dispatcher.BeginInvoke(() =>
            {
                _logs.Add(new LogEntryViewModel(entry));
                while (_logs.Count > _maxLogLines)
                    _logs.RemoveAt(0);
            });
        }

        private void OnUiTick(object? sender, EventArgs e)
        {
            var snap = _signalState.GetSnapshot();
            var stats = _stats.GetSnapshot();

            InCycle = snap.InCycle;
            TcpStatus = snap.TcpStatus;
            SerialStatus = snap.SerialStatus;
            LastSerialOut = snap.LastSerialOut;
            LastTcpFwd = snap.LastTcpFwd;

            OkCount = stats.OkCount;
            NgCount = stats.NgCount;
            TotalCount = stats.Total;
            Rate = stats.Rate;
            RateBarWidth = stats.Rate * 2;

            UpdateSignalDisplays(snap);
            UpdateStatsDisplay();
            UpdateClock();
        }

        private void UpdateSignalDisplays(SignalSnapshot snap)
        {
            if (snap.TcpStatus == SignalConstants.TRUE)
            {
                TcpDisplayText = "TRUE";
                TcpDisplayBrush = BrushFromHex("#10b981");
            }
            else
            {
                TcpDisplayText = "等待中";
                TcpDisplayBrush = BrushFromHex("#9ca3af");
            }

            if (snap.SerialStatus == SignalConstants.START)
            {
                SerialDisplayText = "START";
                SerialDisplayBrush = BrushFromHex("#3b82f6");
            }
            else if (snap.SerialStatus == SignalConstants.OK)
            {
                SerialDisplayText = "OK";
                SerialDisplayBrush = BrushFromHex("#10b981");
            }
            else if (snap.SerialStatus == SignalConstants.NG)
            {
                SerialDisplayText = "NG";
                SerialDisplayBrush = BrushFromHex("#ef4444");
            }
            else
            {
                SerialDisplayText = "等待中";
                SerialDisplayBrush = BrushFromHex("#9ca3af");
            }

            if (snap.LastSerialOut == SignalConstants.TRUE)
            {
                SerialOutText = "已发送 AA 11 01 00 00 00 12 BB";
                SerialOutBrush = BrushFromHex("#059669");
            }
            else
            {
                SerialOutText = "未发送";
                SerialOutBrush = BrushFromHex("#9ca3af");
            }

            if (snap.LastTcpFwd == SignalConstants.OK)
            {
                TcpFwdText = "已转发 OK";
                TcpFwdBrush = BrushFromHex("#059669");
            }
            else if (snap.LastTcpFwd == SignalConstants.NG)
            {
                TcpFwdText = "已转发 NG";
                TcpFwdBrush = BrushFromHex("#dc2626");
            }
            else
            {
                TcpFwdText = "未发送";
                TcpFwdBrush = BrushFromHex("#9ca3af");
            }

            if (snap.InCycle)
            {
                if (snap.SerialStatus == SignalConstants.START && snap.TcpStatus == SignalConstants.NONE)
                {
                    ResultText = "等待 TCP...";
                    ResultBrush = BrushFromHex("#06b6d4");
                    ResultBgBrush = BrushFromHex("#ecfeff");
                }
                else if (snap.TcpStatus == SignalConstants.TRUE && (snap.SerialStatus == SignalConstants.START || snap.SerialStatus == SignalConstants.NONE))
                {
                    ResultText = "已输出, 等待 OK/NG";
                    ResultBrush = BrushFromHex("#f59e0b");
                    ResultBgBrush = BrushFromHex("#fffbeb");
                }
                else if (snap.SerialStatus == SignalConstants.OK)
                {
                    ResultText = "OK  合格";
                    ResultBrush = BrushFromHex("#10b981");
                    ResultBgBrush = BrushFromHex("#ecfdf5");
                }
                else if (snap.SerialStatus == SignalConstants.NG)
                {
                    ResultText = "NG  不良";
                    ResultBrush = BrushFromHex("#ef4444");
                    ResultBgBrush = BrushFromHex("#fef2f2");
                }
                else
                {
                    ResultText = "周期中...";
                    ResultBrush = BrushFromHex("#f59e0b");
                    ResultBgBrush = BrushFromHex("#fffbeb");
                }
            }
            else
            {
                ResultText = "等待开始信号";
                ResultBrush = BrushFromHex("#9ca3af");
                ResultBgBrush = new SolidColorBrush(Colors.White);
            }
        }

        private void UpdateStatsDisplay()
        {
            StatusText = $"周期:{(InCycle ? "运行" : "等待START")}  |  HTTP {_config.HttpInput.Url}  |  串口 {_config.Serial.Port}@{_config.Serial.BaudRate}  |  TCP输出 {_config.TcpOutput.Host}:{_config.TcpOutput.Port}";
        }

        private void UpdateClock()
        {
            ClockText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        public void SimulateEvent(string eventType)
        {
            _eventChannel.Writer.TryWrite(eventType);
            _logService.Log($"[模拟] {eventType}", "模拟");
        }

        public void ResetStats()
        {
            _stats.Reset();
            _logService.Log("[系统] 统计已清零", "系统");
        }

        public void StopAll()
        {
            _uiTimer.Stop();
            _processor.Stop();
            _serialReader.Stop();
            _httpPoller.Stop();
            _logService.Stop();
        }

        private static Brush BrushFromHex(string hex)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class LogEntryViewModel
    {
        public string Timestamp { get; }
        public string Message { get; }
        public string Tag { get; }

        public LogEntryViewModel(LogEntry entry)
        {
            Timestamp = entry.Timestamp.ToString("HH:mm:ss");
            Message = entry.Message;
            Tag = entry.Tag;
        }
    }
}
