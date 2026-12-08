using Avalonia.Controls;
using Avalonia.Input;
using SclTrim.Ui.ViewModels;

namespace SclTrim.Ui.Views.Parts;

/// <summary>SCL 元素编辑器面板：列表双击进入下级（避免 TreeView 选中项绑定的平台差异）。</summary>
public partial class EditorPane : UserControl
{
    /// <summary>加载 AXAML 组件。</summary>
    public EditorPane() => InitializeComponent();

    /// <summary>双击元素项时进入该元素的子层级。</summary>
    private void OnNodeDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is EditorViewModel vm) vm.OpenSelected();
    }
}
