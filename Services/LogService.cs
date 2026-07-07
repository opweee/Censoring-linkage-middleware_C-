using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace MarkingBridge.Services
{
    public record LogEntry(DateTime Timestamp, string Message, string Tag);

    public class LogService
    {
        private readonly Channel<LogEntry> _logChannel;
        private readonly string _logPath;
        private readonly CancellationTokenSource _cts;
        private bool _headerWritten;

        public event Action<LogEntry>? LogAdded;

        public LogService(string logPath)
        {
            _logPath = logPath;
            _logChannel = Channel.CreateUnbounded<LogEntry>(new UnboundedChannelOptions { SingleReader = true });
            _cts = new CancellationTokenSource();
            _ = ProcessLogsAsync(_cts.Token);
        }

        public void Log(string message, string tag = "")
        {
            var entry = new LogEntry(DateTime.Now, message, tag);
            _logChannel.Writer.TryWrite(entry);
        }

        private async Task ProcessLogsAsync(CancellationToken ct)
        {
            var dir = Path.GetDirectoryName(_logPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            await using var writer = new StreamWriter(_logPath, true, System.Text.Encoding.UTF8);

            if (new FileInfo(_logPath).Length == 0)
            {
                await writer.WriteLineAsync("时间,事件,详情,动作");
                await writer.FlushAsync();
            }

            await foreach (var entry in _logChannel.Reader.ReadAllAsync(ct))
            {
                try
                {
                    var ts = entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    var tag = entry.Tag.Replace(",", "；");
                    var msg = entry.Message.Replace(",", "；");
                    await writer.WriteLineAsync($"{ts},{tag},{msg},");
                    await writer.FlushAsync();
                }
                catch { }
                LogAdded?.Invoke(entry);
            }
        }

        public void Stop()
        {
            _cts.Cancel();
            _logChannel.Writer.Complete();
        }
    }
}
