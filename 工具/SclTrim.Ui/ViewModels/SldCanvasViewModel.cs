using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SclTrim.Abstractions.Services;

namespace SclTrim.Ui.ViewModels;

/// <summary>变电站单线图（SLD）编辑：加载布局、拖拽节点、手动/自动连线并保存。</summary>
public partial class SldCanvasViewModel : ViewModelBase
{
    /// <summary>SLD 读写服务。</summary>
    private readonly ISclSldService _sld;
    /// <summary>获取当前打开的 SCL 路径（由主 VM 提供）。</summary>
    private readonly Func<string?> _getSourcePath;
    /// <summary>内存中的 SLD 文档模型。</summary>
    private SldDocument _doc = new() { SubstationName = "" };
    /// <summary>连线模式下已选的第一个节点。</summary>
    private SldNodeVm? _connectFrom;

    /// <summary>创建 SLD 画布 ViewModel。</summary>
    /// <param name="sld">SLD 服务。</param>
    /// <param name="getSourcePath">当前 SCL 文件路径提供函数。</param>
    public SldCanvasViewModel(ISclSldService sld, Func<string?> getSourcePath)
    {
        _sld = sld;
        _getSourcePath = getSourcePath;
    }

    /// <summary>画布上的图形节点（绑定矩形）。</summary>
    public ObservableCollection<SldNodeVm> Nodes { get; } = [];
    /// <summary>节点间连线（绑定线段与标签）。</summary>
    public ObservableCollection<SldEdgeVm> Edges { get; } = [];

    /// <summary>状态栏提示。</summary>
    [ObservableProperty] private string _status = "打开 SCL 后加载单线图";
    /// <summary>true 时点击两节点连线；false 时拖拽移动。</summary>
    [ObservableProperty] private bool _connectMode;

    /// <summary>当前正在拖拽的节点（仅拖拽模式）。</summary>
    public SldNodeVm? Dragging { get; set; }
    /// <summary>指针相对节点左上角的偏移，用于 DragTo 计算。</summary>
    public Point DragOffset { get; set; }

    /// <summary>从当前 SCL 重新加载 SLD 并刷新画布集合。</summary>
    [RelayCommand]
    public void Load()
    {
        var path = _getSourcePath();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            Status = "请先打开 SCL 文件";
            return;
        }

        _doc = _sld.Load(path);
        Rebuild();
        Status = $"已加载 {_doc.Nodes.Count} 节点 / {_doc.Edges.Count} 连线";
    }

    /// <summary>根据 ExtRef 虚端子关系自动补连线。</summary>
    [RelayCommand]
    private void AutoWire()
    {
        var path = _getSourcePath();
        if (string.IsNullOrWhiteSpace(path)) return;
        _doc = _sld.AutoWireFromExtRefs(_doc, path);
        Rebuild();
        Status = $"自动连线后共 {_doc.Edges.Count} 条";
    }

    /// <summary>在拖拽模式与连线模式之间切换。</summary>
    [RelayCommand]
    private void ToggleConnectMode()
    {
        ConnectMode = !ConnectMode;
        _connectFrom = null;
        Status = ConnectMode ? "连线模式：依次点击起点与终点" : "拖拽模式";
    }

    /// <summary>将当前布局写回 SCL。</summary>
    [RelayCommand]
    private void Save()
    {
        var path = _getSourcePath();
        if (string.IsNullOrWhiteSpace(path)) return;
        SyncToDocument();
        var result = _sld.SaveLayout(path, _doc);
        Status = result.Success ? result.Message! : ("保存失败: " + result.Message);
    }

    /// <summary>节点按下：连线模式下选起点/终点；否则开始拖拽。</summary>
    /// <param name="node">被操作的节点。</param>
    /// <param name="pointer">相对画布的指针位置。</param>
    public void BeginDrag(SldNodeVm node, Point pointer)
    {
        if (ConnectMode)
        {
            // 连线模式：第一次点击记录起点，第二次点击不同节点则加边并重建
            if (_connectFrom is null)
            {
                _connectFrom = node;
                Status = $"已选起点 {node.Label}，再点终点";
            }
            else if (_connectFrom.Id != node.Id)
            {
                var id = $"e:{_connectFrom.Id}->{node.Id}:{Guid.NewGuid():N}";
                _doc.Edges.Add(new SldEdge
                {
                    Id = id,
                    FromId = _connectFrom.Id,
                    ToId = node.Id,
                    Kind = "Wire",
                    Label = "wire"
                });
                _connectFrom = null;
                Rebuild();
                Status = "已添加连线";
            }

            return;
        }

        // 拖拽模式：记录节点与指针偏移，后续 DragTo 更新 X/Y
        Dragging = node;
        DragOffset = new Point(pointer.X - node.X, pointer.Y - node.Y);
    }

    /// <summary>拖拽中更新节点坐标（不小于 0）并刷新连线几何。</summary>
    /// <param name="pointer">当前指针位置。</param>
    public void DragTo(Point pointer)
    {
        if (Dragging is null) return;
        Dragging.X = Math.Max(0, pointer.X - DragOffset.X);
        Dragging.Y = Math.Max(0, pointer.Y - DragOffset.Y);
        RefreshEdges();
    }

    /// <summary>结束拖拽并将 UI 坐标同步回文档模型。</summary>
    public void EndDrag()
    {
        Dragging = null;
        SyncToDocument();
    }

    /// <summary>用 <see cref="_doc"/> 重建 <see cref="Nodes"/> 与 <see cref="Edges"/>。</summary>
    private void Rebuild()
    {
        Nodes.Clear();
        foreach (var n in _doc.Nodes)
            Nodes.Add(new SldNodeVm(n));
        RefreshEdges();
    }

    /// <summary>根据节点当前位置重算边的起止点与标签位置。</summary>
    private void RefreshEdges()
    {
        var map = Nodes.ToDictionary(n => n.Id);
        Edges.Clear();
        foreach (var e in _doc.Edges)
        {
            if (!map.TryGetValue(e.FromId, out var a) || !map.TryGetValue(e.ToId, out var b))
                continue;
            Edges.Add(new SldEdgeVm(e, a, b));
        }
    }

    /// <summary>把 ViewModel 节点的 X/Y/宽高写回 <see cref="_doc"/> 中对应节点。</summary>
    private void SyncToDocument()
    {
        foreach (var n in Nodes)
        {
            var m = _doc.Nodes.FirstOrDefault(x => x.Id == n.Id);
            if (m is null) continue;
            m.X = n.X;
            m.Y = n.Y;
            m.Width = n.Width;
            m.Height = n.Height;
        }
    }
}

/// <summary>SLD 画布上的一个可拖拽图形节点。</summary>
public partial class SldNodeVm : ObservableObject
{
    /// <summary>由领域节点构造，并按 Kind 设置填充色。</summary>
    /// <param name="n">SLD 节点模型。</param>
    public SldNodeVm(SldNode n)
    {
        Id = n.Id;
        Kind = n.Kind;
        Label = n.Label;
        X = n.X;
        Y = n.Y;
        Width = n.Width;
        Height = n.Height;
        Fill = n.Kind switch
        {
            "VoltageLevel" => Brush.Parse("#DBEAFE"),
            "Bay" => Brush.Parse("#DCFCE7"),
            "Ied" => Brush.Parse("#FEF3C7"),
            _ => Brush.Parse("#E2E8F0")
        };
    }

    /// <summary>节点唯一 ID。</summary>
    public string Id { get; }
    /// <summary>节点类型（电压等级、间隔、IED 等）。</summary>
    public string Kind { get; }
    /// <summary>显示标签。</summary>
    public string Label { get; }
    /// <summary>节点填充画刷。</summary>
    public IBrush Fill { get; }

    /// <summary>左上角 X（画布坐标）。</summary>
    [ObservableProperty] private double _x;
    /// <summary>左上角 Y。</summary>
    [ObservableProperty] private double _y;
    /// <summary>矩形宽度。</summary>
    [ObservableProperty] private double _width;
    /// <summary>矩形高度。</summary>
    [ObservableProperty] private double _height;

    /// <summary>矩形中心点，供连线起止点计算。</summary>
    public Point Center => new(X + Width / 2, Y + Height / 2);
}

/// <summary>两个节点之间的连线视图（随节点 PropertyChanged 更新几何）。</summary>
public partial class SldEdgeVm : ObservableObject
{
    /// <summary>创建边并订阅两端节点位置变化。</summary>
    /// <param name="edge">边模型。</param>
    /// <param name="from">起点节点 VM。</param>
    /// <param name="to">终点节点 VM。</param>
    public SldEdgeVm(SldEdge edge, SldNodeVm from, SldNodeVm to)
    {
        Label = edge.Label ?? edge.Kind;
        Stroke = edge.Kind switch
        {
            "Goose" => Brush.Parse("#DC2626"),
            "Sv" => Brush.Parse("#2563EB"),
            _ => Brush.Parse("#64748B")
        };
        From = from;
        To = to;
        UpdateGeometry();
        from.PropertyChanged += (_, _) => UpdateGeometry();
        to.PropertyChanged += (_, _) => UpdateGeometry();
    }

    /// <summary>起点节点。</summary>
    public SldNodeVm From { get; }
    /// <summary>终点节点。</summary>
    public SldNodeVm To { get; }
    /// <summary>边标签文本。</summary>
    public string Label { get; }
    /// <summary>线条颜色（按 Goose/Sv/普通区分）。</summary>
    public IBrush Stroke { get; }

    /// <summary>线段起点（绑定）。</summary>
    [ObservableProperty] private Point _start;
    /// <summary>线段终点。</summary>
    [ObservableProperty] private Point _end;
    /// <summary>标签 X。</summary>
    [ObservableProperty] private double _midX;
    /// <summary>标签 Y（略高于线段中点）。</summary>
    [ObservableProperty] private double _midY;

    /// <summary>根据两端 Center 更新线段与标签坐标。</summary>
    private void UpdateGeometry()
    {
        Start = From.Center;
        End = To.Center;
        MidX = (Start.X + End.X) / 2;
        MidY = (Start.Y + End.Y) / 2 - 10;
    }
}