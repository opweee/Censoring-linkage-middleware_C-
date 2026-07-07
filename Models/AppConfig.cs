using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MarkingBridge.Models
{
    public class AppConfig
    {
        [JsonPropertyName("serial")]
        public SerialConfig Serial { get; set; } = new();

        [JsonPropertyName("http_input")]
        public HttpInputConfig HttpInput { get; set; } = new();

        [JsonPropertyName("tcp_input")]
        public TcpInputConfig TcpInput { get; set; } = new();

        [JsonPropertyName("tcp_output")]
        public TcpOutputConfig TcpOutput { get; set; } = new();

        [JsonPropertyName("appearance")]
        public AppearanceConfig Appearance { get; set; } = new();

        public static AppConfig Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    var cfg = JsonSerializer.Deserialize<AppConfig>(json);
                    if (cfg != null) return cfg;
                }
            }
            catch { }

            var defaultConfig = new AppConfig();
            defaultConfig.Save(path);
            return defaultConfig;
        }

        public void Save(string path)
        {
            var options = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            File.WriteAllText(path, JsonSerializer.Serialize(this, options));
        }
    }

    public class SerialConfig
    {
        [JsonPropertyName("port")]
        public string Port { get; set; } = "COM1";

        [JsonPropertyName("baudrate")]
        public int BaudRate { get; set; } = 9600;

        [JsonPropertyName("bytesize")]
        public int ByteSize { get; set; } = 8;

        [JsonPropertyName("parity")]
        public string Parity { get; set; } = "N";

        [JsonPropertyName("stopbits")]
        public int StopBits { get; set; } = 1;

        [JsonPropertyName("pc_code")]
        public string PcCode { get; set; } = "22";

        [JsonPropertyName("mcu_code")]
        public string McuCode { get; set; } = "11";

        [JsonPropertyName("ok_sig")]
        public string OkSig { get; set; } = "01";

        [JsonPropertyName("ng_sig")]
        public string NgSig { get; set; } = "02";

        [JsonPropertyName("start_sig")]
        public string StartSig { get; set; } = "04";

        [JsonPropertyName("none_sig")]
        public string NoneSig { get; set; } = "00";

        [JsonPropertyName("output_enabled")]
        public bool OutputEnabled { get; set; } = true;

        // Frame header/tail and reserved bytes (HEX strings like "AA", "BB", "00")
        [JsonPropertyName("frame_header")]
        public string FrameHeaderHex { get; set; } = "AA";

        [JsonPropertyName("frame_tail")]
        public string FrameTailHex { get; set; } = "BB";

        [JsonPropertyName("reserved_byte4")]
        public string ReservedByte4 { get; set; } = "00";

        [JsonPropertyName("reserved_byte5")]
        public string ReservedByte5 { get; set; } = "00";
    }

    public class HttpInputConfig
    {
        [JsonPropertyName("url")]
        public string Url { get; set; } = "http://192.168.137.98:18095/lingpao4/pass";

        [JsonPropertyName("true_keyword")]
        public string TrueKeyword { get; set; } = "TRUE";

        [JsonPropertyName("interval_ms")]
        public int IntervalMs { get; set; } = 500;
    }

    public class TcpInputConfig
    {
        [JsonPropertyName("listen_host")]
        public string ListenHost { get; set; } = "0.0.0.0";

        [JsonPropertyName("listen_port")]
        public int ListenPort { get; set; } = 8080;

        [JsonPropertyName("true_keyword")]
        public string TrueKeyword { get; set; } = "true";
    }

    public class TcpOutputConfig
    {
        [JsonPropertyName("host")]
        public string Host { get; set; } = "127.0.0.1";

        [JsonPropertyName("port")]
        public int Port { get; set; } = 9000;

        [JsonPropertyName("output_ok")]
        public string OutputOk { get; set; } = "OK";

        [JsonPropertyName("output_ng")]
        public string OutputNg { get; set; } = "NG";
    }

    public class AppearanceConfig
    {
        [JsonPropertyName("window_title")]
        public string WindowTitle { get; set; } = "打码联动中间件 — 信号管理器";

        [JsonPropertyName("window_size")]
        public string WindowSize { get; set; } = "1060x720";

        [JsonPropertyName("show_sim_panel")]
        public bool ShowSimPanel { get; set; } = true;

        [JsonPropertyName("auto_scroll_log")]
        public bool AutoScrollLog { get; set; } = true;

        [JsonPropertyName("max_log_lines")]
        public int MaxLogLines { get; set; } = 500;
    }
}
