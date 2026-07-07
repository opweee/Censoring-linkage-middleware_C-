using System.Windows;
using MarkingBridge.Views;

namespace MarkingBridge
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var mainWindow = new MainWindow
            {
                Title = "打码联动中间件 — 信号管理器",
                Width = 1060,
                Height = 720,
                MinWidth = 960,
                MinHeight = 620
            };

            mainWindow.Show();
        }
    }
}
