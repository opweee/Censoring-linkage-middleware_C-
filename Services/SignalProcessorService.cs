using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using MarkingBridge.Models;

namespace MarkingBridge.Services
{
    public class SignalProcessorService
    {
        private readonly SignalState _signalState;
        private readonly SerialReaderService _serialReader;
        private readonly TcpForwarderService _tcpForwarder;
        private readonly Statistics _stats;
        private readonly LogService _logService;
        private readonly Channel<string> _eventChannel;
        private CancellationTokenSource? _cts;

        public event Action<string, string>? OnTriggered;

        public SignalProcessorService(
            SignalState signalState,
            SerialReaderService serialReader,
            TcpForwarderService tcpForwarder,
            Statistics stats,
            LogService logService,
            Channel<string> eventChannel)
        {
            _signalState = signalState;
            _serialReader = serialReader;
            _tcpForwarder = tcpForwarder;
            _stats = stats;
            _logService = logService;
            _eventChannel = eventChannel;
        }

        public void Start()
        {
            _cts = new CancellationTokenSource();
            _ = Task.Run(() => ProcessEventsAsync(_cts.Token));
        }

        public void Stop()
        {
            _cts?.Cancel();
        }

        private async Task ProcessEventsAsync(CancellationToken ct)
        {
            await foreach (var eventType in _eventChannel.Reader.ReadAllAsync(ct))
            {
                try
                {
                    await ProcessEventAsync(eventType);
                }
                catch (Exception ex)
                {
                    _logService.Log($"[处理器] 异常: {ex.Message}", "处理器");
                }
            }
        }

        private async Task ProcessEventAsync(string eventType)
        {
            switch (eventType)
            {
                case "start":
                    _signalState.StartCycle();
                    _logService.Log("[触发] == START 收到, 周期开始 ==" , "触发");
                    break;

                case "tcp_true":
                    if (!_signalState.InCycle)
                    {
                        _logService.Log("[触发] 非周期中, TCP true 忽略", "触发");
                        break;
                    }

                    if (_signalState.LastSerialOut == SignalConstants.TRUE)
                    {
                        _logService.Log("[触发] 本周期已发送过串口帧, TCP true 再次收到也忽略", "触发");
                        break;
                    }

                    _signalState.SetTcpTrue();
                    await _serialReader.WriteFrameAsync();
                    _signalState.SetSerialOutputDone();
                    _logService.Log("[触发] == TCP true, 串口输出 AA 11 01 00 00 00 校验 BB =", "触发");
                    break;

                case "ok":
                    if (_signalState.InCycle)
                    {
                        _signalState.SetSerialOk();
                        var (ok1, payload1, err1) = await _tcpForwarder.SendAsync(SignalConstants.OK);
                        if (ok1)
                        {
                            _signalState.SetTcpForward(SignalConstants.OK);
                            _logService.Log($"[触发] == 串口 OK, TCP转发 {payload1} ==", "触发");
                        }
                        else
                        {
                            _logService.Log($"[触发] TCP转发失败: {err1}", "触发");
                        }
                        _stats.AddOk();
                    }
                    else
                    {
                        _logService.Log("[触发] 非周期中, 串口 OK 忽略", "触发");
                    }
                    break;

                case "ng":
                    if (_signalState.InCycle)
                    {
                        _signalState.SetSerialNg();
                        var (ok2, payload2, err2) = await _tcpForwarder.SendAsync(SignalConstants.NG);
                        if (ok2)
                        {
                            _signalState.SetTcpForward(SignalConstants.NG);
                            _logService.Log($"[触发] == 串口 NG, TCP转发 {payload2} ==", "触发");
                        }
                        else
                        {
                            _logService.Log($"[触发] TCP转发失败: {err2}", "触发");
                        }
                        _stats.AddNg();
                    }
                    else
                    {
                        _logService.Log("[触发] 非周期中, 串口 NG 忽略", "触发");
                    }
                    break;
            }
        }
    }
}

