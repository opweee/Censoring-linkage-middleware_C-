using System;
using System.IO.Ports;
using System.Windows;
using MarkingBridge.Models;

namespace MarkingBridge.Views
{
    public partial class SettingsWindow : Window
    {
        private readonly AppConfig _config;
        private readonly Action<AppConfig>? _onSave;

        public SettingsWindow(AppConfig config, Action<AppConfig>? onSave = null)
        {
            _config = config;
            _onSave = onSave;
            InitializeComponent();
            LoadConfig();
            RefreshPorts();
        }

        private void LoadConfig()
        {
            // Serial tab
            CbBaudrate.Text = _config.Serial.BaudRate.ToString();
            TxtPcCode.Text = _config.Serial.PcCode;
            TxtMcuCode.Text = _config.Serial.McuCode;
            TxtOkSig.Text = _config.Serial.OkSig;
            TxtNgSig.Text = _config.Serial.NgSig;
            TxtStartSig.Text = _config.Serial.StartSig;
            TxtNoneSig.Text = _config.Serial.NoneSig;
            ChkSerialOutput.IsChecked = _config.Serial.OutputEnabled;

            // Frame protocol custom fields
            TxtFrameHeader.Text = _config.Serial.FrameHeaderHex;
            TxtFrameTail.Text = _config.Serial.FrameTailHex;
            TxtReserved4.Text = _config.Serial.ReservedByte4;
            TxtReserved5.Text = _config.Serial.ReservedByte5;

            // HTTP tab
            TxtHttpUrl.Text = _config.HttpInput.Url;
            TxtHttpInterval.Text = _config.HttpInput.IntervalMs.ToString();
            TxtTrueKeyword.Text = _config.HttpInput.TrueKeyword;

            // TCP tab
            TxtTcpHost.Text = _config.TcpOutput.Host;
            TxtTcpPort.Text = _config.TcpOutput.Port.ToString();
            TxtTcpOk.Text = _config.TcpOutput.OutputOk;
            TxtTcpNg.Text = _config.TcpOutput.OutputNg;

            // UI settings tab
            ChkAutoScrollLog.IsChecked = _config.Appearance.AutoScrollLog;
            TxtMaxLogLines.Text = _config.Appearance.MaxLogLines.ToString();
            BtnSimPanelToggle.Content = _config.Appearance.ShowSimPanel ? "隐藏调试按钮" : "显示调试按钮";
        }

        private void RefreshPorts()
        {
            try
            {
                var ports = SerialPort.GetPortNames();
                if (ports.Length > 0)
                {
                    CbPortName.ItemsSource = ports;
                    var configuredPort = _config.Serial.Port;
                    if (Array.IndexOf(ports, configuredPort) >= 0)
                    {
                        CbPortName.SelectedItem = configuredPort;
                    }
                    else
                    {
                        CbPortName.SelectedIndex = 0;
                    }
                }
                else
                {
                    CbPortName.ItemsSource = new[] { "(未检测到串口)" };
                    CbPortName.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"刷新串口列表失败: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnRefreshPorts(object sender, RoutedEventArgs e) => RefreshPorts();

        private void OnToggleSimPanelNow(object sender, RoutedEventArgs e)
        {
            _config.Appearance.ShowSimPanel = !_config.Appearance.ShowSimPanel;
            BtnSimPanelToggle.Content = _config.Appearance.ShowSimPanel ? "隐藏调试按钮" : "显示调试按钮";
            MessageBox.Show(_config.Appearance.ShowSimPanel ? "调试按钮已显示，保存配置后生效。" : "调试按钮已隐藏，保存配置后生效。",
                "打码联动中间件", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnSave(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate
                if (string.IsNullOrWhiteSpace(CbPortName.Text) || CbPortName.Text == "(未检测到串口)")
                {
                    MessageBox.Show("请选择有效的串口端口。", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(TxtHttpInterval.Text, out var intervalMs) || intervalMs < 100)
                {
                    MessageBox.Show("轮询间隔无效，最小值 100ms。", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(TxtTcpPort.Text, out var tcpPort) || tcpPort <= 0 || tcpPort > 65535)
                {
                    MessageBox.Show("TCP 端口无效，有效范围 1-65535。", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(CbBaudrate.Text, out var baudrate) || baudrate <= 0)
                {
                    MessageBox.Show("波特率无效。", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(TxtMaxLogLines.Text, out var maxLogLines) || maxLogLines < 100 || maxLogLines > 5000)
                {
                    MessageBox.Show("最大日志行数无效，范围 100-5000。", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate hex fields
                if (!IsValidHex(TxtPcCode.Text) || !IsValidHex(TxtMcuCode.Text) ||
                    !IsValidHex(TxtOkSig.Text) || !IsValidHex(TxtNgSig.Text) ||
                    !IsValidHex(TxtStartSig.Text) || !IsValidHex(TxtNoneSig.Text) ||
                    !IsValidHex(TxtFrameHeader.Text) || !IsValidHex(TxtFrameTail.Text) ||
                    !IsValidHex(TxtReserved4.Text) || !IsValidHex(TxtReserved5.Text))
                {
                    MessageBox.Show("设备代号、信号值和帧协议字段必须为十六进制字符串 (如 01, AA)。", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate HTTP URL
                if (string.IsNullOrWhiteSpace(TxtHttpUrl.Text) ||
                    (!TxtHttpUrl.Text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                     !TxtHttpUrl.Text.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("HTTP 轮询地址无效，必须以 http:// 或 https:// 开头。", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate TCP host
                if (string.IsNullOrWhiteSpace(TxtTcpHost.Text))
                {
                    MessageBox.Show("TCP 目标地址不能为空。", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate output text
                if (string.IsNullOrWhiteSpace(TxtTcpOk.Text) || string.IsNullOrWhiteSpace(TxtTcpNg.Text))
                {
                    MessageBox.Show("TCP 输出文本不能为空。", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Save to config
                _config.Serial.Port = CbPortName.Text.Trim();
                _config.Serial.BaudRate = baudrate;
                _config.Serial.PcCode = TxtPcCode.Text.Trim();
                _config.Serial.McuCode = TxtMcuCode.Text.Trim();
                _config.Serial.OkSig = TxtOkSig.Text.Trim();
                _config.Serial.NgSig = TxtNgSig.Text.Trim();
                _config.Serial.StartSig = TxtStartSig.Text.Trim();
                _config.Serial.NoneSig = TxtNoneSig.Text.Trim();
                _config.Serial.OutputEnabled = ChkSerialOutput.IsChecked ?? false;
                _config.Serial.FrameHeaderHex = TxtFrameHeader.Text.Trim();
                _config.Serial.FrameTailHex = TxtFrameTail.Text.Trim();
                _config.Serial.ReservedByte4 = TxtReserved4.Text.Trim();
                _config.Serial.ReservedByte5 = TxtReserved5.Text.Trim();

                _config.HttpInput.Url = TxtHttpUrl.Text.Trim();
                _config.HttpInput.IntervalMs = intervalMs;
                _config.HttpInput.TrueKeyword = TxtTrueKeyword.Text.Trim();

                _config.TcpOutput.Host = TxtTcpHost.Text.Trim();
                _config.TcpOutput.Port = tcpPort;
                _config.TcpOutput.OutputOk = TxtTcpOk.Text.Trim();
                _config.TcpOutput.OutputNg = TxtTcpNg.Text.Trim();

                _config.Appearance.AutoScrollLog = ChkAutoScrollLog.IsChecked ?? true;
                _config.Appearance.MaxLogLines = maxLogLines;

                _onSave?.Invoke(_config);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存失败: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool IsValidHex(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            try
            {
                _ = Convert.ToInt32(value.Trim(), 16);
                return true;
            }
            catch { return false; }
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
