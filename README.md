# 打码联动中间件 (C# / WPF 版)

TCP + 串口信号联动判定系统的 C# WPF 重写版本，替代 Python 原版。

## 架构差异

| 维度 | Python 原版 | C# 新版 |
|------|------------|---------|
| GUI 框架 | tkinter | WPF (.NET 8) |
| 并发模型 | threading.Thread | async/await + Task |
| 事件传递 | queue.Queue | System.Threading.Channels |
| UI 更新 | after(50ms) 轮询 | INotifyPropertyChanged 数据绑定 |
| 打包方式 | PyInstaller ~30MB | 单文件发布 ~15MB |
| 启动速度 | 3-5 秒 | < 1 秒 |

## 新增功能 (v2.0)

- ✅ **系统配置对话框** — 4 个标签页：串口、HTTP输入、TCP输出、协议说明
- ✅ **配置热重载** — 保存后自动重启服务，无需重启程序
- ✅ **串口列表刷新** — 自动检测可用 COM 端口
- ✅ **输入验证** — 端口、波特率、IP、关键字等参数合法性检查
- ✅ **SignalState.Reset()** — 配置重置时清除状态机

## 项目结构

```
打码联动中间件C#/
├── App.xaml / App.xaml.cs          # 应用程序入口
├── 打码联动中间件C#.csproj          # 项目文件
├── Models/
│   ├── SignalState.cs              # 线程安全的信号状态机
│   ├── Statistics.cs               # 统计计数器
│   ├── AppConfig.cs                # 配置加载/保存 (JSON)
│   └── FrameProtocol.cs            # UART 8字节帧协议
├── Services/
│   ├── LogService.cs               # CSV 日志 (Channel 异步写入)
│   ├── SerialReaderService.cs      # 串口读取帧解析
│   ├── HttpPollerService.cs        # HTTP SSE 监听
│   ├── TcpForwarderService.cs      # TCP 转发客户端
│   └── SignalProcessorService.cs   # 事件处理状态机
├── ViewModels/
│   └── MainViewModel.cs            # MVVM 主视图模型
├── Views/
│   ├── MainWindow.xaml             # 主窗口 UI
│   └── SettingsWindow.xaml         # 系统配置对话框
├── Controls/
│   └── LedIndicator.xaml           # LED 自定义控件
└── Converters/
    └── RateToGridLengthConverter.cs # 值转换器
```

## 运行方式

### 开发调试
```bash
dotnet restore
dotnet run
```

### 发布单文件
```bash
dotnet publish -c Release -r win-x64 --self-contained false /p:PublishSingleFile=true
```

发布输出在 `bin/Release/net8.0-windows/win-x64/publish/` 目录。

## UART 帧协议

| 位置 | 说明 | 示例 |
|------|------|------|
| 字节0 | 帧头 0xAA | AA |
| 字节1 | 设备代号 (MCU→PC=22, PC→MCU=11) | 22 |
| 字节2 | 信号位2: OK=01 / NG=02 / 无=00 | 01 |
| 字节3 | 信号位3: START=04 / 无=00 | 00 |
| 字节4 | 预留 | 00 |
| 字节5 | 预留 | 00 |
| 字节6 | 校验和 (字节1-5的低8位) | 23 |
| 字节7 | 帧尾 0xBB | BB |

## 测试

Python 原版的 240 项单元测试可用作验证基准。计划 Roslyn 单元测试项目将移植这些测试。

## 已知差异

- 当前版本使用简单 TCP 套接字实现 SSE 解析（与 Python 的 http.client 等效）
- 运行需要 .NET 8 Desktop Runtime（安装时会提示下载）
