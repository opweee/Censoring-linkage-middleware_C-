using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using MarkingBridge.Models;

namespace MarkingBridge.Services
{
    public class TcpForwarderService
    {
        private readonly TcpOutputConfig _config;

        public TcpForwarderService(TcpOutputConfig config)
        {
            _config = config;
        }

        public async Task<(bool success, string payload, string? error)> SendAsync(string signal)
        {
            var payload = signal == SignalConstants.OK ? _config.OutputOk : _config.OutputNg;

            try
            {
                using var client = new TcpClient { SendTimeout = 3000, ReceiveTimeout = 3000 };
                await client.ConnectAsync(_config.Host, _config.Port);
                var bytes = Encoding.UTF8.GetBytes(payload);
                await client.GetStream().WriteAsync(bytes, 0, bytes.Length);
                await client.GetStream().FlushAsync();
                return (true, payload, null);
            }
            catch (Exception ex)
            {
                return (false, payload, ex.Message);
            }
        }
    }
}
