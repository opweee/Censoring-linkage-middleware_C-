using System;
using System.Windows;
using MarkingBridge.Models;
using MarkingBridge.ViewModels;

namespace MarkingBridge.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vm;
        private readonly string _configPath;

        public MainWindow()
        {
            InitializeComponent();

            var appDir = System.AppDomain.CurrentDomain.BaseDirectory;
            _configPath = System.IO.Path.Combine(appDir, "config.json");
            var config = AppConfig.Load(_configPath);

            _vm = new MainViewModel(config);
            DataContext = _vm;
        }

        private void OnOpenConfig(object sender, RoutedEventArgs e)
        {
            var config = _vm.GetConfig();
            var settingsWindow = new SettingsWindow(config, OnConfigSaved)
            {
                Owner = this
            };
            settingsWindow.ShowDialog();
        }

        private void OnConfigSaved(AppConfig newConfig)
        {
            try
            {
                // Save appearance toggle directly without restarting services
                if (newConfig.Appearance.ShowSimPanel != _vm.SimPanelVisible)
                {
                    _vm.SimPanelVisible = newConfig.Appearance.ShowSimPanel;
                }

                newConfig.Save(_configPath);
                _vm.ReloadConfig(newConfig);
                MessageBox.Show("配置已保存并生效", "打码联动中间件",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存配置失败: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnResetStats(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("确定要清零统计数据吗？", "确认",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _vm.ResetStats();
            }
        }

        private void OnSimulateStart(object sender, RoutedEventArgs e) => _vm.SimulateEvent("start");
        private void OnSimulateTcpTrue(object sender, RoutedEventArgs e) => _vm.SimulateEvent("tcp_true");
        private void OnSimulateOk(object sender, RoutedEventArgs e) => _vm.SimulateEvent("ok");
        private void OnSimulateNg(object sender, RoutedEventArgs e) => _vm.SimulateEvent("ng");

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (MessageBox.Show("确定要退出中间件吗？", "退出",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.No)
            {
                e.Cancel = true;
                return;
            }
            _vm.StopAll();
            base.OnClosing(e);
        }
    }
}
