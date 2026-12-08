using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SclTrim.Abstractions.Models;
using SclTrim.Abstractions.Services;
using System.Collections.ObjectModel;

namespace SclTrim.Ui.ViewModels;

/// <summary>
/// SCL 元素编辑器 ViewModel（仿 OpenSCD 编辑器布局）：
/// 左侧元素层级列表、右侧属性编辑、底部新建元素向导与模板校验/清理。
/// 所有修改经 <see cref="ISclEditService"/> 落到内存文档，保存由主工具栏统一处理。
/// </summary>
public partial class EditorViewModel : ViewModelBase
{
    private readonly ISclEditService _edits;
    private readonly Action<string> _log;
    private readonly Action _onStateChanged;
    private readonly Stack<string> _pathStack = new();
    private string _rootPath = SclPath.Root;
    private IReadOnlyList<string>? _rootFilter;
    private EditorBrowseStyle _browseStyle = EditorBrowseStyle.Flat;
    private string _currentElementPath = SclPath.Root;
    private bool _suppressSelection;

    /// <summary>构造编辑器 VM，注入共享的编辑服务与状态回调。</summary>
    public EditorViewModel(ISclEditService edits, Action<string>? log = null, Action? onStateChanged = null)
    {
        _edits = edits;
        _log = log ?? (_ => { });
        _onStateChanged = onStateChanged ?? (() => { });
        Refresh();
    }

    /// <summary>当前层级路径（面包屑）。</summary>
    [ObservableProperty] private string _currentPath = SclPath.Root;

    /// <summary>当前选中元素的显示名。</summary>
    [ObservableProperty] private string _currentElementLabel = "未选中元素";

    /// <summary>最近一次操作结果。</summary>
    [ObservableProperty] private string _resultText = "就绪";

    /// <summary>编辑器标题（随左侧插件切换）。</summary>
    [ObservableProperty] private string _title = "SCL 编辑器";

    /// <summary>当前层级的元素列表。</summary>
    [ObservableProperty] private EditorNodeViewModel? _selectedNode;

    /// <summary>当前选中的新建元素向导。</summary>
    [ObservableProperty] private WizardItemViewModel? _selectedWizard;

    /// <summary>树中选中的节点。</summary>
    [ObservableProperty] private EditorTreeNodeViewModel? _selectedTreeNode;

    /// <summary>是否使用扁平列表。</summary>
    public bool IsFlatList => _browseStyle == EditorBrowseStyle.Flat;

    /// <summary>是否使用树（IED / 通信 / 模板）。</summary>
    public bool IsTreeMode => !IsFlatList;

    /// <summary>元素列表数据源。</summary>
    public ObservableCollection<EditorNodeViewModel> Nodes { get; } = [];

    /// <summary>元素树根（IED 树或分组视图）。</summary>
    public ObservableCollection<EditorTreeNodeViewModel> TreeRoots { get; } = [];

    /// <summary>选中元素的属性表。</summary>
    public ObservableCollection<AttributeRowViewModel> Attributes { get; } = [];

    /// <summary>当前元素可用的新建向导。</summary>
    public ObservableCollection<WizardItemViewModel> AvailableWizards { get; } = [];

    /// <summary>当前向导的属性输入字段。</summary>
    public ObservableCollection<WizardFieldViewModel> WizardFields { get; } = [];

    /// <summary>模板校验发现项。</summary>
    public ObservableCollection<TemplateFindingViewModel> Findings { get; } = [];

    /// <summary>切换插件时设置根路径、根层过滤、浏览样式与标题。</summary>
    public void SetRoot(string rootPath, IReadOnlyList<string>? filter, string title,
        EditorBrowseStyle browseStyle = EditorBrowseStyle.Flat)
    {
        _rootPath = rootPath;
        _rootFilter = filter;
        _browseStyle = browseStyle;
        Title = title;
        _pathStack.Clear();
        CurrentPath = rootPath;
        _currentElementPath = rootPath;
        OnPropertyChanged(nameof(IsFlatList));
        OnPropertyChanged(nameof(IsTreeMode));
        Refresh();
    }

    /// <summary>重新加载当前层级与属性面板（也可由主视图模型在文档切换后调用）。</summary>
    [RelayCommand]
    public void Refresh()
    {
        _suppressSelection = true;
        try
        {
            var children = _edits.GetChildren(CurrentPath);
            if (_rootFilter is not null && string.Equals(CurrentPath, _rootPath, StringComparison.Ordinal))
                children = children.Where(c => _rootFilter.Contains(c.Name, StringComparer.Ordinal)).ToList();

            Nodes.Clear();
            EditorNodeViewModel? match = null;
            foreach (var c in children)
            {
                var node = new EditorNodeViewModel
                {
                    Path = c.Path,
                    Name = c.Name,
                    Label = c.Label,
                    ChildCount = c.ChildCount
                };
                Nodes.Add(node);
                if (string.Equals(c.Path, _currentElementPath, StringComparison.Ordinal)) match = node;
            }
            SelectedNode = match;
            RebuildTree();
            LoadAttributes(_currentElementPath);
            LoadWizards();
        }
        finally
        {
            _suppressSelection = false;
        }
    }

    /// <summary>回到上一级（用进入历史而非解析路径，避免属性值含斜杠时误判）。</summary>
    [RelayCommand]
    private void Up()
    {
        CurrentPath = _pathStack.Count > 0 ? _pathStack.Pop() : _rootPath;
        _currentElementPath = CurrentPath;
        Refresh();
    }

    /// <summary>双击列表项：进入该元素层级，同时把该元素作为属性编辑对象。</summary>
    public void OpenSelected()
    {
        if (SelectedNode is null) return;
        _pathStack.Push(CurrentPath);
        CurrentPath = SelectedNode.Path;
        _currentElementPath = SelectedNode.Path;
        Refresh();
    }

    /// <summary>选中列表项时刷新属性面板与可用向导。</summary>
    partial void OnSelectedNodeChanged(EditorNodeViewModel? value)
    {
        if (_suppressSelection || value is null) return;
        _currentElementPath = value.Path;
        LoadAttributes(value.Path);
        LoadWizards();
    }

    /// <summary>选中树节点时刷新属性面板。</summary>
    partial void OnSelectedTreeNodeChanged(EditorTreeNodeViewModel? value)
    {
        if (_suppressSelection || value is null || value.IsVirtual) return;
        _currentElementPath = value.Path;
        CurrentPath = value.Path;
        LoadAttributes(value.Path);
        LoadWizards();
    }

    private void RebuildTree()
    {
        TreeRoots.Clear();
        SelectedTreeNode = null;
        var rootChildren = _edits.GetChildren(_rootPath);
        switch (_browseStyle)
        {
            case EditorBrowseStyle.IedTree:
                foreach (var ied in rootChildren.Where(c => c.Name == SclElementNames.Ied))
                    TreeRoots.Add(BuildRealTree(ied, maxDepth: 8));
                break;
            case EditorBrowseStyle.Communication:
                var comm = rootChildren.FirstOrDefault(c => c.Name == SclElementNames.Communication);
                if (comm is null) break;
                TreeRoots.Add(BuildTypedFolder("子网", SclCommunicationGroup.SubNetwork.LocalName(), comm.Path));
                TreeRoots.Add(BuildTypedFolder("GSE 报文", SclCommunicationGroup.GSE.LocalName(), comm.Path));
                TreeRoots.Add(BuildTypedFolder("SMV 报文", SclCommunicationGroup.SMV.LocalName(), comm.Path));
                TreeRoots.Add(BuildTypedFolder("接入点", SclCommunicationGroup.ConnectedAP.LocalName(), comm.Path));
                break;
            case EditorBrowseStyle.Templates:
                var dtt = rootChildren.FirstOrDefault(c => c.Name == SclElementNames.DataTypeTemplates);
                if (dtt is null) break;
                foreach (var kind in SclCatalog.TemplateKinds)
                    TreeRoots.Add(BuildTypedFolder(kind.LocalName(), kind.LocalName(), dtt.Path));
                break;
        }
    }

    private EditorTreeNodeViewModel BuildTypedFolder(string label, string localName, string startPath)
    {
        var folder = new EditorTreeNodeViewModel { Name = localName, Label = label, IsVirtual = true };
        foreach (var el in DescendantsOf(startPath, localName))
            folder.Children.Add(BuildRealTree(el, maxDepth: 4));
        return folder;
    }

    private EditorTreeNodeViewModel BuildRealTree(SclElementInfo info, int maxDepth)
    {
        var node = new EditorTreeNodeViewModel
        {
            Path = info.Path,
            Name = info.Name,
            Label = info.Label
        };
        if (maxDepth <= 0) return node;
        foreach (var child in _edits.GetChildren(info.Path))
            node.Children.Add(BuildRealTree(child, maxDepth - 1));
        return node;
    }

    private IEnumerable<SclElementInfo> DescendantsOf(string startPath, string localName)
    {
        foreach (var child in _edits.GetChildren(startPath))
        {
            if (string.Equals(child.Name, localName, StringComparison.Ordinal))
                yield return child;
            foreach (var nested in DescendantsOf(child.Path, localName))
                yield return nested;
        }
    }

    /// <summary>切换向导时重建输入字段。</summary>
    partial void OnSelectedWizardChanged(WizardItemViewModel? value) => BuildWizardFields(value);

    private void LoadAttributes(string path)
    {
        Attributes.Clear();
        var info = _edits.GetElement(path);
        CurrentElementLabel = info?.Label ?? "未选中元素";
        if (info is null) return;
        foreach (var a in info.Attributes)
            Attributes.Add(new AttributeRowViewModel
            {
                Name = a.Name,
                Value = a.Value,
                IsRequired = a.IsRequired
            });
    }

    private void LoadWizards()
    {
        var name = _edits.GetElement(_currentElementPath)?.Name ??
                   (string.Equals(CurrentPath, SclPath.Root, StringComparison.Ordinal) ? SclElement.SCL.Xml() : "");
        var items = _edits.WizardCatalog
            .Where(w => w.AllowedParents.Contains("*") ||
                        w.AllowedParents.Contains(name, StringComparer.Ordinal))
            .Select(w => new WizardItemViewModel { Key = w.Key, Label = w.Label, Spec = w })
            .ToList();
        // 根层按插件过滤，例如「IED 编辑器」只提供 IED 向导（仿 OpenSCD 插件菜单）。
        if (_rootFilter is not null && string.Equals(CurrentPath, _rootPath, StringComparison.Ordinal))
            items = items.Where(i => _rootFilter.Contains(i.Spec.ElementName, StringComparer.Ordinal)).ToList();

        AvailableWizards.Clear();
        foreach (var item in items) AvailableWizards.Add(item);
        SelectedWizard = AvailableWizards.FirstOrDefault();
    }

    private void BuildWizardFields(WizardItemViewModel? wizard)
    {
        WizardFields.Clear();
        if (wizard is null) return;
        var spec = wizard.Spec;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in spec.RequiredAttributes.Concat(spec.DefaultAttributes.Keys))
        {
            if (!seen.Add(key)) continue;
            spec.DefaultAttributes.TryGetValue(key, out var def);
            WizardFields.Add(new WizardFieldViewModel
            {
                Name = key,
                Label = spec.RequiredAttributes.Contains(key, StringComparer.Ordinal) ? key + " *" : key,
                Value = def ?? ""
            });
        }
        // 带文本内容的 SCL 元素（P / EnumVal / Val / Voltage 等）提供文本输入。
        if (spec.DefaultText is not null || HasElementText(spec.ElementName))
        {
            WizardFields.Add(new WizardFieldViewModel
            {
                Name = SclAttr.ElementText,
                Label = "文本内容",
                Value = spec.DefaultText ?? ""
            });
        }
    }

    /// <summary>把属性面板的修改写回当前元素。</summary>
    [RelayCommand]
    private void ApplyAttributes()
    {
        var values = Attributes.ToDictionary(
            a => a.Name,
            a => string.IsNullOrWhiteSpace(a.Value) ? null : (string?)a.Value,
            StringComparer.Ordinal);
        var result = _edits.SetAttributes(_currentElementPath, values);
        Report(result.Message);
        if (result.Success) Refresh();
    }

    /// <summary>按当前向导在选中元素下新建子元素。</summary>
    [RelayCommand]
    private void AddElement()
    {
        if (SelectedWizard is null)
        {
            ResultText = "请先选择要新建的元素类型。";
            return;
        }
        var defaults = SelectedWizard.Spec.DefaultAttributes;
        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var field in WizardFields)
        {
            var v = field.Value;
            if (string.IsNullOrWhiteSpace(v) && defaults.TryGetValue(field.Name, out var def)) v = def;
            values[field.Name] = string.IsNullOrWhiteSpace(v) ? null : v;
        }
        var result = _edits.InsertElement(_currentElementPath, SelectedWizard.Key, values);
        Report(result.Message + (result.Path is null ? "" : $"  路径：{result.Path}"));
        if (result.Success) Refresh();
    }

    /// <summary>删除当前选中元素。</summary>
    [RelayCommand]
    private void RemoveElement()
    {
        var result = _edits.RemoveElement(_currentElementPath);
        Report(result.Message);
        if (result.Success) Up();
    }

    /// <summary>DataTypeTemplates 一致性校验（OpenSCD ValidateTemplates）。</summary>
    [RelayCommand]
    private void ValidateTemplates()
    {
        var result = _edits.ValidateTemplates();
        Findings.Clear();
        foreach (var f in result.Findings)
            Findings.Add(new TemplateFindingViewModel
            {
                Severity = f.Severity.ToString(),
                Code = f.Code,
                Message = f.Message,
                Location = f.Location ?? ""
            });
        ResultText = $"模板校验：错误 {result.ErrorCount}，警告 {result.WarningCount}" +
                     (result.IsValid ? "（通过）" : "（未通过）");
        _log(ResultText);
    }

    /// <summary>清理未引用元素（OpenSCD Cleanup）。</summary>
    [RelayCommand]
    private void Cleanup()
    {
        var result = _edits.Cleanup();
        ResultText = $"清理完成：数据类型模板 {result.RemovedTypes}，空数据集 {result.RemovedDataSets}，孤立地址 {result.RemovedAddresses}";
        foreach (var detail in result.Details) _log("清理: " + detail);
        _log(ResultText);
        _onStateChanged();
        Refresh();
    }

    private static bool HasElementText(string elementName) =>
        elementName is nameof(SclElement.P) or nameof(SclElement.EnumVal) or nameof(SclElement.Val)
            or nameof(SclElement.Voltage) or nameof(SclElement.BitRate) or nameof(SclElement.MinTime)
            or nameof(SclElement.MaxTime) or nameof(SclElement.Text) or nameof(SclElement.IEDName);

    private void Report(string message)
    {
        ResultText = message;
        _log("编辑: " + message);
        _onStateChanged();
    }
}
