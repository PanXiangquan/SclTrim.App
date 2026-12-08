using SclTrim.Abstractions.Models;

namespace SclTrim.Ui.ViewModels;

/// <summary>左侧功能区插件目录。要加菜单只在这里加一条。</summary>
internal static class EditorPluginCatalog
{
    /// <summary>完整插件列表（工作区 / 编辑器 / 订阅），界面再按文件类型过滤。</summary>
    public static EditorPluginViewModel[] Create() =>
    [
        Workspace(EditorPluginKind.Workflow, EditorPluginMode.Workflow,
            "工程流程", "合并 / 裁剪 / 回写 / 比对 / 清单 / 虚端子", "⚙"),
        Workspace(EditorPluginKind.Online, EditorPluginMode.Online,
            "在线 MMS", "真机 MMS 连接、读取与写值", "◉"),
        Editor(EditorPluginKind.Ied, "IED 编辑器", "IED / AP / LD / LN 树", "▣",
            SclElement.IED, EditorBrowseStyle.IedTree),
        Editor(EditorPluginKind.Substation, "一次设备", "Substation / 电压等级 / 间隔 / 一次设备 / 端子", "⌁",
            SclElement.Substation),
        Editor(EditorPluginKind.Communication, "通信配置", "子网 / GSE / SMV 分组", "⇄",
            SclElement.Communication, EditorBrowseStyle.Communication),
        Editor(EditorPluginKind.Templates, "数据类型模板", "LNodeType / DOType / DAType / EnumType 分栏", "◇",
            SclElement.DataTypeTemplates, EditorBrowseStyle.Templates),
        Editor(EditorPluginKind.Header, "文件头与历史", "Header / History / Hitem", "▤",
            SclElement.Header),
        Editor(EditorPluginKind.TemplateValidate, "模板校验与清理", "ValidateTemplates / Cleanup", "✓"),
        Binding(EditorPluginKind.GooseMessage, "GOOSE 报文", "控制块 → ExtRef 报文绑定",
            SclPublishService.GOOSE, isData: false),
        Binding(EditorPluginKind.GooseData, "GOOSE 数据", "FCDA → ExtRef 数据绑定",
            SclPublishService.GOOSE, isData: true),
        Binding(EditorPluginKind.SvMessage, "SV 报文", "采样值控制块报文绑定",
            SclPublishService.SV, isData: false),
        Binding(EditorPluginKind.SvData, "SV 数据", "采样值 FCDA 数据绑定",
            SclPublishService.SV, isData: true),
    ];

    /// <summary>工作区插件（工程流程、在线 MMS）。</summary>
    /// <param name="kind">插件种类，用于能力互锁。</param>
    /// <param name="mode">打开后显示哪一页。</param>
    /// <param name="title">菜单标题。</param>
    /// <param name="hint">副标题。</param>
    /// <param name="glyph">图标字符。</param>
    private static EditorPluginViewModel Workspace(
        EditorPluginKind kind, EditorPluginMode mode, string title, string hint, string glyph) =>
        new()
        {
            Title = title,
            Hint = hint,
            RootPath = SclPath.Root,
            Mode = mode,
            Glyph = glyph,
            PluginKind = kind,
            Group = EditorPluginGroup.Workspace
        };

    /// <summary>元素编辑器插件，可限制根层只显示某类元素。</summary>
    /// <param name="kind">插件种类。</param>
    /// <param name="title">菜单标题。</param>
    /// <param name="hint">副标题。</param>
    /// <param name="glyph">图标字符。</param>
    /// <param name="filter">根层过滤的 SCL 元素；空表示不过滤。</param>
    /// <param name="browse">浏览样式（扁平 / IED 树 / 通信分栏 / 模板分栏）。</param>
    private static EditorPluginViewModel Editor(
        EditorPluginKind kind, string title, string hint, string glyph,
        SclElement? filter = null, EditorBrowseStyle browse = EditorBrowseStyle.Flat) =>
        new()
        {
            Title = title,
            Hint = hint,
            RootPath = SclPath.Root,
            Filter = filter is { } el ? [el.Xml()] : null,
            Mode = EditorPluginMode.Editor,
            Glyph = glyph,
            BrowseStyle = browse,
            PluginKind = kind,
            Group = EditorPluginGroup.Editor
        };

    /// <summary>GOOSE/SV 订阅矩阵插件。</summary>
    /// <param name="kind">插件种类。</param>
    /// <param name="title">菜单标题。</param>
    /// <param name="hint">副标题。</param>
    /// <param name="service">GOOSE 或 SV。</param>
    /// <param name="isData">true 按 FCDA 数据绑定；false 按控制块报文绑定。</param>
    private static EditorPluginViewModel Binding(
        EditorPluginKind kind, string title, string hint, SclPublishService service, bool isData) =>
        new()
        {
            Title = title,
            Hint = hint,
            RootPath = SclPath.Root,
            Mode = EditorPluginMode.Binding,
            Glyph = "⇉",
            BindingServiceType = service.ServiceTypeName(),
            BindingIsData = isData,
            PluginKind = kind,
            Group = EditorPluginGroup.Subscribe
        };
}
