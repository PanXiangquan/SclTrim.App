using Avalonia;
using System;

namespace SclTrim.Desktop;

/// <summary>
/// 薄宿主入口：配置 Avalonia。须为 public，供 AXAML 预览器反射。
/// </summary>
public static class Program
{
    /// <summary>桌面进程入口，启动经典桌面生命周期。</summary>
    /// <param name="args">命令行参数。</param>
    [STAThread]
    public static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>构建 Avalonia 应用：平台探测、字体与诊断日志。</summary>
    /// <returns>可 Start 的 AppBuilder。</returns>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}