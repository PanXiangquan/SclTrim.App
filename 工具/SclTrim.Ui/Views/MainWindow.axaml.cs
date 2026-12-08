using Avalonia.Controls;

namespace SclTrim.Ui.Views;

/// <summary>桌面应用主窗口壳层，承载 <see cref="MainView"/> 与主 ViewModel。</summary>
public partial class MainWindow : Window
{
    /// <summary>加载 AXAML 并初始化控件树。</summary>
    public MainWindow()
    {
        InitializeComponent();
    }
}