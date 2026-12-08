using CommunityToolkit.Mvvm.ComponentModel;
using SclTrim.Abstractions.Models;

namespace SclTrim.Ui.ViewModels;

/// <summary>左侧插件导航的工作模式。</summary>
public enum EditorPluginMode
{
    /// <summary>SCL 元素编辑器（元素列表 + 属性 + 新建向导）。</summary>
    Editor,

    /// <summary>工程流程页（原有合并/裁剪/回写/比对/清单/在线 Tab）。</summary>
    Workflow,

    /// <summary>在线 MMS 页。</summary>
    Online,

    /// <summary>GOOSE/SV 订阅矩阵。</summary>
    Binding
}

/// <summary>元素浏览样式。</summary>
public enum EditorBrowseStyle
{
    /// <summary>扁平列表 + 双击进入（默认）。</summary>
    Flat,

    /// <summary>IED → AP → LD → LN 树。</summary>
    IedTree,

    /// <summary>通信：子网 / GSE / SMV 分组。</summary>
    Communication,

    /// <summary>模板：LNodeType / DOType / DAType / EnumType 分组。</summary>
    Templates
}

/// <summary>左侧插件导航项（仿 OpenSCD 的插件菜单）。</summary>
public sealed class EditorPluginViewModel : ViewModelBase
{
    /// <summary>显示名称。</summary>
    public required string Title { get; init; }

    /// <summary>副标题说明。</summary>
    public required string Hint { get; init; }

    /// <summary>进入编辑器时的根路径（通常为 /SCL）。</summary>
    public required string RootPath { get; init; }

    /// <summary>根层只显示这些元素名；null 表示显示全部。</summary>
    public IReadOnlyList<string>? Filter { get; init; }

    /// <summary>导航模式。</summary>
    public required EditorPluginMode Mode { get; init; }

    /// <summary>菜单图标字符。</summary>
    public string Glyph { get; init; } = "▦";

    /// <summary>元素浏览样式（仅 Editor 模式有效）。</summary>
    public EditorBrowseStyle BrowseStyle { get; init; } = EditorBrowseStyle.Flat;

    /// <summary>订阅矩阵：GOOSE 或 SV。</summary>
    public string BindingServiceType { get; init; } = "GOOSE";

    /// <summary>订阅矩阵：是否按 FCDA 数据绑定。</summary>
    public bool BindingIsData { get; init; }

    /// <summary>插件种类（能力互锁）。</summary>
    public EditorPluginKind PluginKind { get; init; }

    /// <summary>左侧大类：工作区 / 编辑器 / 订阅。</summary>
    public EditorPluginGroup Group { get; init; }
}

/// <summary>元素树节点（IED 树 / 通信与模板分组）。</summary>
public sealed class EditorTreeNodeViewModel : ViewModelBase
{
    /// <summary>可回传服务的路径；虚拟分组为空。</summary>
    public string Path { get; init; } = "";

    /// <summary>元素本地名或分组键。</summary>
    public required string Name { get; init; }

    /// <summary>显示文本。</summary>
    public required string Label { get; init; }

    /// <summary>是否为分组文件夹（无 SCL 路径）。</summary>
    public bool IsVirtual { get; init; }

    /// <summary>子节点。</summary>
    public System.Collections.ObjectModel.ObservableCollection<EditorTreeNodeViewModel> Children { get; } = [];
}

/// <summary>元素列表中的一行。</summary>
public sealed class EditorNodeViewModel : ViewModelBase
{
    /// <summary>可回传服务的路径。</summary>
    public required string Path { get; init; }

    /// <summary>元素本地名。</summary>
    public required string Name { get; init; }

    /// <summary>显示文本。</summary>
    public required string Label { get; init; }

    /// <summary>子元素个数。</summary>
    public int ChildCount { get; init; }

    /// <summary>右侧提示文本。</summary>
    public string ChildCountLabel => ChildCount > 0 ? $"{ChildCount} 项 ›" : "›";
}

/// <summary>属性面板中可编辑的一行。</summary>
public sealed partial class AttributeRowViewModel : ViewModelBase
{
    /// <summary>属性名。</summary>
    public required string Name { get; init; }

    /// <summary>是否必填属性。</summary>
    public bool IsRequired { get; init; }

    /// <summary>属性值（双向绑定）。</summary>
    [ObservableProperty] private string _value = "";

    /// <summary>显示标签（必填加星号）。</summary>
    public string Label => IsRequired ? Name + " *" : Name;
}

/// <summary>新建元素向导下拉项。</summary>
public sealed class WizardItemViewModel : ViewModelBase
{
    /// <summary>向导键。</summary>
    public required string Key { get; init; }

    /// <summary>显示名称。</summary>
    public required string Label { get; init; }

    /// <summary>底层规格（用于生成输入字段）。</summary>
    public required WizardSpec Spec { get; init; }
}

/// <summary>新建元素向导中的一个属性输入字段。</summary>
public sealed partial class WizardFieldViewModel : ViewModelBase
{
    /// <summary>属性名。</summary>
    public required string Name { get; init; }

    /// <summary>显示标签。</summary>
    public required string Label { get; init; }

    /// <summary>输入值（双向绑定）。</summary>
    [ObservableProperty] private string _value = "";
}

/// <summary>模板校验结果显示行。</summary>
public sealed class TemplateFindingViewModel : ViewModelBase
{
    /// <summary>严重级别文本。</summary>
    public required string Severity { get; init; }

    /// <summary>规则代码。</summary>
    public required string Code { get; init; }

    /// <summary>说明。</summary>
    public required string Message { get; init; }

    /// <summary>位置。</summary>
    public required string Location { get; init; }
}
