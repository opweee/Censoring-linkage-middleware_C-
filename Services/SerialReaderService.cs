using System;
using System.IO.Ports;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using MarkingBridge.Models;

namespace MarkingBridge.Services
{
    public class SerialReaderService
    {
        private readonly SignalState _signalState;
        private readonly SerialConfig _config;
        private readonly Channel<string> _eventChannel;
        private readonly LogService _logService;
        private readonly FrameProtocol _protocol;
        private SerialPort? _serialPort;
        private CancellationTokenSource? _cts;
        private string _lastCmdType = "";
        private DateTime _lastCmdTime = DateTime.MinValue;
        private readonly int _dedupMs = 50;
        private bool _outputEnabled;
        private byte _okSig;
        private byte _noneSig;
        private byte _pcCode;

        public event Action<string, string>? OnEvent;

        public SerialReaderService(
            SignalState signalState,
            SerialConfig config,
            Channel<string> eventChannel,
            LogService logService)
        {
            _signalState = signalState;
            _config = config;
            _eventChannel = eventChannel;
            _logService = logService;
            _protocol = new FrameProtocol(config);
            _outputEnabled = config.OutputEnabled;
            _okSig = _protocol.SigOk;
            _noneSig = _protocol.SigNone;
            _pcCode = _protocol.PcCode;
        }

        public void Start()
        {
            _cts = new CancellationTokenSource();
            _ = Task.Run(() => RunAsync(_cts.Token));
        }

        public void Stop()
        {
            _cts?.Cancel();
            try { _serialPort?.Close(); } catch { }
        }

        public async Task WriteFrameAsync()
        {
            if (!_outputEnabled || _serialPort == null || !_serialPort.IsOpen) return;

            try
            {
                var frame = _protocol.BuildPcToMcuFrame(_okSig, _noneSig);
                for (int i = 0; i < 3; i++)
                {
                    await _serialPort.BaseStream.WriteAsync(frame, 0, frame.Length);
                    await _serialPort.BaseStream.FlushAsync();
                    await Task.Delay(10);
                }
                _logService.Log($"[串口输出] -> {FrameProtocol.FrameToHex(frame)} (连续×3, 间隔10ms)", "串口");
            }
            catch (Exception ex)
            {
                _logService.Log($"[串口输出] 失败: {ex.Message}", "串口");
            }
        }

        private async Task RunAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if (_serialPort == null || !_serialPort.IsOpen)
                    {
                        if (!OpenPort())
                        {
                            await Task.Delay(5000, ct);
                            continue;
                        }
                    }

                    await ReadAndParseAsync(ct);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    _logService.Log($"[串口] 异常: {ex.Message}, 尝试重连...", "串口");
                    try { _serialPort?.Close(); } catch { }
                    _serialPort = null;
                    await Task.Delay(2000, ct);
                }
            }
        }

        private bool OpenPort()
        {
            try
            {
                _serialPort = new SerialPort(_config.Port, _config.BaudRate, Parity.None, 8, StopBits.One)
                {
                    ReadTimeout = 1000,
                    WriteTimeout = 1000
                };
                _serialPort.Open();
                _logService.Log($"[串口] 已打开 {_config.Port} @ {_config.BaudRate}bps", "串口");
                return true;
            }
            catch (Exception ex)
            {
                _logService.Log($"[串口] 打开失败 {_config.Port}: {ex.Message}, 5秒后重试", "串口");
                return false;
            }
        }

        private async Task ReadAndParseAsync(CancellationToken ct)
        {
            var buffer = new byte[_protocol.FrameLength * 4];
            int bufLen = 0;

            while (!ct.IsCancellationRequested && _serialPort?.IsOpen == true)
            {
                try
                {
                    int bytesToRead = 1;
                    if (_serialPort.BytesToRead > 0)
                        bytesToRead = Math.Min(_serialPort.BytesToRead, buffer.Length - bufLen);

                    int read = await _serialPort.BaseStream.ReadAsync(buffer, bufLen, bytesToRead, ct);
                    if (read == 0) continue;
                    bufLen += read;

                    // Parse frames
                    while (bufLen >= _protocol.FrameLength)
                    {
                        int headerIdx = Array.IndexOf(buffer, _protocol.FrameHeader, 0, bufLen);
                        if (headerIdx < 0)
                        {
                            bufLen = 0;
                            break;
                        }
                        if (headerIdx > 0)
                        {
                            Array.Copy(buffer, headerIdx, buffer, 0, bufLen - headerIdx);
                            bufLen -= headerIdx;
                            continue;
                        }

                        if (bufLen < _protocol.FrameLength)
                            break;

                        var frame = new byte[_protocol.FrameLength];
                        Array.Copy(buffer, 0, frame, 0, _protocol.FrameLength);

                        if (frame[7] == _protocol.FrameTail)
                        {
                            var (valid, cmdType, reason) = _protocol.VerifyFrame(frame);
                            if (valid)
                            {
                                if (frame[1] == _pcCode)
                                {
                                    DispatchCmd(cmdType!, frame);
                                }
                                else
                                {
                                    _logService.Log($"[串口] 设备代号不匹配: 期望{_config.PcCode}, 收到{frame[1]:X2}", "串口");
                                }
                            }
                            else
                            {
                                _logService.Log($"[串口] 帧校验失败: {reason}", "串口");
                            }
                            Array.Copy(buffer, _protocol.FrameLength, buffer, 0, bufLen - _protocol.FrameLength);
                            bufLen -= _protocol.FrameLength;
                        }
                        else
                        {
                            Array.Copy(buffer, 1, buffer, 0, bufLen - 1);
                            bufLen--;
                        }
                    }
                }
                catch (OperationCanceledException) { break; }
                catch (TimeoutException) { continue; }
                catch (Exception ex)
                {
                    _logService.Log($"[串口] 读取错误: {ex.Message}", "串口");
                    break;
                }
            }
        }

        private void DispatchCmd(string cmdType, byte[] frame)
        {
            var now = DateTime.UtcNow;
            if (cmdType == _lastCmdType && (now - _lastCmdTime).TotalMilliseconds < _dedupMs)
                return;

            _lastCmdType = cmdType;
            _lastCmdTime = now;

            var hex = FrameProtocol.FrameToHex(frame);
            _logService.Log($"[串口] 收到 {cmdType} 帧: {hex}", "串口");

            switch (cmdType)
            {
                case "START":
                    _eventChannel.Writer.TryWrite("start");
                    break;
                case "OK":
                    _eventChannel.Writer.TryWrite("ok");
                    break;
                case "NG":
                    _eventChannel.Writer.TryWrite("ng");
                    break;
            }
        }
    }
}
