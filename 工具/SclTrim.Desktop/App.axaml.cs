using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Iec61850.Online.Libiec61850;
using SclTrim.Core;
using SclTrim.Desktop.Services;
using SclTrim.Ui.ViewModels;
using SclTrim.Ui.Views;

namespace SclTrim.Desktop;

/// <summary>组合根：注册全部 Core 服务并注入 UI。</summary>
public partial class App : Application
{
    /// <summary>加载应用级 AXAML 资源。</summary>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>框架就绪后创建主窗口、注册 Core 服务与在线 MMS 客户端。</summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var files = new AvaloniaFilePickerService(() => desktop.MainWindow);
            var semantic = new SclValidateService();
            var schema = new SclSchemaValidateService(semantic);
            var online = new OnlineViewModel(new Libiec61850MmsClient());

            var vm = new MainViewModel(
                new SclDocumentService(),
                new SclBrowseService(),
                new SclTrimService(),
                new SclMergeService(),
                new SclUpdateService(),
                semantic,
                new SclVirtualTerminalService(),
                new SclDiffService(),
                new SclIedEditService(),
                new SclInventoryService(),
                schema,
                new SclBindingService(),
                new SclSsdService(),
                new SclSedService(),
                new SclSldService(),
                files,
                new SclEditService(),
                new SclSubscriptionService(),
                new SclInteropGateService(semantic, schema),
                online);

            desktop.MainWindow = new MainWindow { DataContext = vm };
            // 主窗口创建后再绑定，保证文件对话框有有效 TopLevel
            files.SetWindowProvider(() => desktop.MainWindow);
        }

        base.OnFrameworkInitializationCompleted();
    }
}