using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using SclTrim.Ui.ViewModels;

namespace SclTrim.Ui.Views;

/// <summary>单线图（SLD）画布：处理节点拖拽与指针事件并转发到 ViewModel。</summary>
public partial class SldCanvasView : UserControl
{
    /// <summary>加载 SLD 画布 AXAML 并挂接指针事件。</summary>
    public SldCanvasView()
    {
        InitializeComponent();
    }

    /// <summary>当前绑定的 SLD ViewModel（可能为空）。</summary>
    private SldCanvasViewModel? Vm => DataContext as SldCanvasViewModel;

    /// <summary>节点被按下：开始拖拽或在连线模式下选点。</summary>
    private void OnNodePressed(object? sender, PointerPressedEventArgs e)
    {
        if (Vm is null || sender is not Control { Tag: SldNodeVm node })
            return;

        var board = this.FindControl<Canvas>("Board");
        if (board is null) return;
        var p = e.GetPosition(board);
        Vm.BeginDrag(node, p);
        e.Pointer.Capture(board);
        e.Handled = true;
    }

    /// <summary>画布空白处按下（连线模式下可扩展为取消选点）。</summary>
    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 背景点击时连线起点的清除逻辑在 VM 内按需处理
    }

    /// <summary>拖拽移动中更新节点坐标。</summary>
    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (Vm?.Dragging is null || sender is not Canvas board)
            return;
        Vm.DragTo(e.GetPosition(board));
    }

    /// <summary>释放指针，结束拖拽并写回文档模型。</summary>
    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (Vm is null) return;
        Vm.EndDrag();
        e.Pointer.Capture(null);
    }
}