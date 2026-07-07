using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using MarkingBridge.Models;

namespace MarkingBridge.Services
{
    public class HttpPollerService
    {
        private readonly SignalState _signalState;
        private readonly HttpInputConfig _config;
        private readonly Channel<string> _eventChannel;
        private readonly LogService _logService;
        private readonly TcpClient _tcpClient;
        private CancellationTokenSource? _cts;

        public event Action<string>? OnTcpTrue;

        public HttpPollerService(
            SignalState signalState,
            HttpInputConfig config,
            Channel<string> eventChannel,
            LogService logService)
        {
            _signalState = signalState;
            _config = config;
            _eventChannel = eventChannel;
            _logService = logService;
            _tcpClient = new TcpClient { SendTimeout = 5000, ReceiveTimeout = 10000 };
        }

        public void Start()
        {
            _cts = new CancellationTokenSource();
            _ = Task.Run(() => RunAsync(_cts.Token));
        }

        public void Stop()
        {
            _cts?.Cancel();
            try { _tcpClient.Close(); } catch { }
        }

        private async Task RunAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await ConnectAndReadAsync(ct);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    _logService.Log($"[HTTP SSE] 连接异常: {ex.Message}, {Math.Max(_config.IntervalMs / 1000.0, 1.0):F0}s后重连", "HTTP");
                }

                var reconnectDelay = Math.Max(_config.IntervalMs / 1000.0, 1.0);
                var steps = (int)(reconnectDelay * 10);
                for (int i = 0; i < steps && !ct.IsCancellationRequested; i++)
                    await Task.Delay(100, ct);
            }
        }

        private async Task ConnectAndReadAsync(CancellationToken ct)
        {
            // Parse URL: http://host:port/path
            var uri = new UriBuilder(_config.Url);
            var host = uri.Host;
            var port = uri.Port;
            var path = uri.Path + uri.Query;

            _logService.Log($"[HTTP SSE] 连接 {host}:{port}{path}", "HTTP");

            try
            {
                await _tcpClient.ConnectAsync(host, port, ct);
            }
            catch (Exception ex)
            {
                _logService.Log($"[HTTP SSE] 连接失败: {ex.Message}", "HTTP");
                return;
            }

            try
            {
                // Send HTTP GET request
                var requestBytes = Encoding.ASCII.GetBytes(
                    $"GET {path} HTTP/1.1\r\n" +
                    $"Host: {host}\r\n" +
                    $"Accept: text/event-stream\r\n" +
                    $"Cache-Control: no-cache\r\n" +
                    $"Connection: keep-alive\r\n" +
                    $"\r\n");

                await _tcpClient.GetStream().WriteAsync(requestBytes, 0, requestBytes.Length, ct);
                await _tcpClient.GetStream().FlushAsync(ct);

                await ReadSseStreamAsync(ct);
            }
            catch (Exception ex)
            {
                _logService.Log($"[HTTP SSE] 连接错误: {ex.Message}", "HTTP");
            }
            finally
            {
                try { _tcpClient.Close(); } catch { }
            }
        }

        private async Task ReadSseStreamAsync(CancellationToken ct)
        {
            var stream = _tcpClient.GetStream();
            var buffer = new byte[4096];
            int lineCount = 0;
            var dataBuffer = "";

            while (!ct.IsCancellationRequested && _tcpClient.Connected)
            {
                int bytesRead;
                try
                {
                    bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, ct);
                }
                catch (IOException) { break; }
                catch (OperationCanceledException) { break; }

                if (bytesRead == 0)
                {
                    _logService.Log("[HTTP SSE] 连接关闭(EOF), 将重连", "HTTP");
                    break;
                }

                var chunk = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                dataBuffer += chunk;

                // Process lines
                int lineEnd;
                while ((lineEnd = dataBuffer.IndexOf('\n')) >= 0)
                {
                    var line = dataBuffer.Substring(0, lineEnd).TrimEnd('\r');
                    dataBuffer = dataBuffer.Substring(lineEnd + 1);

                    if (string.IsNullOrEmpty(line))
                        continue;

                    lineCount++;

                    if (line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                    {
                        var payload = line.Substring(5).Trim();

                        if (lineCount <= 5)
                            _logService.Log($"[HTTP SSE] 首批数据: {payload}", "HTTP");

                        if (!_signalState.InCycle)
                        {
                            if (lineCount <= 6)
                                _logService.Log("[HTTP SSE] 已连接但未在周期中, 请先通过串口发送 START", "HTTP");
                            continue;
                        }

                        if (payload.IndexOf(_config.TrueKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            _logService.Log($"[HTTP SSE] 匹配 true: {payload}", "HTTP");
                            _eventChannel.Writer.TryWrite("tcp_true");
                        }
                    }
                }
            }
        }
    }
}
