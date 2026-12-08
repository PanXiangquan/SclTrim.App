using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SclTrim.Abstractions.Models;
using SclTrim.Abstractions.Services;
using System.Collections.ObjectModel;

namespace SclTrim.Ui.ViewModels;

/// <summary>
/// <see cref="MainViewModel"/> 的编辑器部分：OpenSCD 风格顶栏命令、左侧插件导航、
/// 新建工程 / 保存 / 撤销重做，并把元素编辑器接入当前文档。
/// </summary>
public partial class MainViewModel
{
    /// <summary>当前选中的左侧插件。</summary>
    [ObservableProperty] private EditorPluginViewModel? _selectedPlugin;

    /// <summary>顶栏显示的编辑器状态（脏标记 / 撤销重做深度）。</summary>
    [ObservableProperty] private string _editorStateSummary = "未打开文档";

    /// <summary>新建工程时选择的 SCL 文件类型。</summary>
    [ObservableProperty] private SclFileKind _newProjectKind = SclFileKind.Scd;

    /// <summary>是否显示元素编辑器。</summary>
    [ObservableProperty] private bool _isEditorVisible;

    /// <summary>是否显示工程流程页（默认页）。</summary>
    [ObservableProperty] private bool _isWorkflowVisible = true;

    /// <summary>是否显示在线 MMS 页。</summary>
    [ObservableProperty] private bool _isOnlineVisible;

    /// <summary>是否显示 GOOSE/SV 订阅矩阵。</summary>
    [ObservableProperty] private bool _isBindingVisible;

    /// <summary>左侧大类：0 工作区 / 1 编辑器 / 2 订阅。</summary>
    [ObservableProperty] private int _pluginGroupIndex;

    /// <summary>功能条「工作区」选中。</summary>
    public bool NavWorkspace => PluginGroupIndex == 0;

    /// <summary>功能条「编辑器」选中。</summary>
    public bool NavEditor => PluginGroupIndex == 1;

    /// <summary>功能条「订阅」选中。</summary>
    public bool NavSubscribe => PluginGroupIndex == 2;

    /// <summary>切换左侧功能大类（三个按钮同一行）。</summary>
    [RelayCommand]
    private void SelectPluginGroup(string? index)
    {
        if (int.TryParse(index, out var i) && i is >= 0 and <= 2)
            PluginGroupIndex = i;
    }

    /// <summary>编辑器/订阅大类因文件类型未解锁时显示说明。</summary>
    public bool ShowPluginLockHint =>
        (PluginGroupIndex == 1 && !Caps.HasDocument) ||
        (PluginGroupIndex == 2 && !Caps.CanBind);

    /// <summary>未锁定时显示插件列表。</summary>
    public bool ShowPluginList => !ShowPluginLockHint;

    /// <summary>左侧锁定页的操作说明。</summary>
    public string PluginLockHint =>
        PluginGroupIndex == 2 ? Caps.HintSubscribeTab : Caps.HintEditorTab;

    /// <summary>合并按钮悬停：含门槛拦截原因。</summary>
    public string HintMergeCommand =>
        CanRunEngineering
            ? Caps.HintMerge
            : "合并已锁定。请先打开 SCL，再点「工程 → 互操作校验」。语义错误必须改文件；仅 XSD 问题可勾选「强制工程操作」。";

    /// <summary>新建工程可选择的 SCL 类型。</summary>
    public IReadOnlyList<SclFileKind> NewProjectKinds { get; } =
        [SclFileKind.Scd, SclFileKind.Icd, SclFileKind.Cid, SclFileKind.Iid, SclFileKind.Ssd];

    /// <summary>元素编辑器 VM（与顶部工具栏共享同一编辑服务）。</summary>
    public EditorViewModel Editor { get; private set; } = null!;

    /// <summary>GOOSE/SV 订阅矩阵 VM。</summary>
    public BindingMatrixViewModel Binding { get; private set; } = null!;

    /// <summary>当前大类下、且被能力位允许的插件。</summary>
    public ObservableCollection<EditorPluginViewModel> EditorPlugins { get; } = [];

    /// <summary>全部插件定义（按类型过滤后显示）。</summary>
    private readonly EditorPluginViewModel[] _allPlugins = EditorPluginCatalog.Create();

    /// <summary>按当前文件类型与左侧大类刷新可见插件。</summary>
    internal void RefreshEditorPlugins(bool keepSelection = false)
    {
        var group = PluginGroupIndex switch
        {
            1 => EditorPluginGroup.Editor,
            2 => EditorPluginGroup.Subscribe,
            _ => EditorPluginGroup.Workspace
        };

        var keep = keepSelection ? SelectedPlugin : null;
        EditorPlugins.Clear();
        foreach (var p in _allPlugins)
        {
            if (p.Group != group) continue;
            if (!Caps.AllowsPlugin(p.PluginKind)) continue;
            EditorPlugins.Add(p);
        }

        if (keep is not null && EditorPlugins.Contains(keep))
            SelectedPlugin = keep;
        else
            SelectedPlugin = EditorPlugins.FirstOrDefault();
    }

    partial void OnPluginGroupIndexChanged(int value)
    {
        RefreshEditorPlugins();
        NotifyPluginHints();
    }

    private void NotifyPluginHints()
    {
        OnPropertyChanged(nameof(ShowPluginLockHint));
        OnPropertyChanged(nameof(ShowPluginList));
        OnPropertyChanged(nameof(PluginLockHint));
        OnPropertyChanged(nameof(HintMergeCommand));
        OnPropertyChanged(nameof(NavWorkspace));
        OnPropertyChanged(nameof(NavEditor));
        OnPropertyChanged(nameof(NavSubscribe));
    }

    /// <summary>切换左侧插件：切换中央页面并设置编辑器根层过滤。</summary>
    partial void OnSelectedPluginChanged(EditorPluginViewModel? value)
    {
        if (value is null) return;
        IsEditorVisible = value.Mode == EditorPluginMode.Editor;
        IsWorkflowVisible = value.Mode == EditorPluginMode.Workflow;
        IsOnlineVisible = value.Mode == EditorPluginMode.Online;
        IsBindingVisible = value.Mode == EditorPluginMode.Binding;
        if (value.Mode == EditorPluginMode.Editor)
            Editor.SetRoot(value.RootPath, value.Filter, value.Title, value.BrowseStyle);
        if (value.Mode == EditorPluginMode.Binding)
            Binding.Configure(value.BindingServiceType, value.BindingIsData);
    }

    /// <summary>新建 SCL 工程（OpenSCD New Project），按扩展名生成合规骨架。</summary>
    [RelayCommand]
    private async Task NewProjectAsync()
    {
        var path = await _files.PickSaveFileAsync("新建 SCL 工程",
            "new_project." + Ext(NewProjectKind), SclFilters());
        if (path is null) return;

        var kind = KindFromPath(path);
        var result = _edits.NewProject(new NewProjectOptions
        {
            Kind = kind,
            HeaderId = Path.GetFileNameWithoutExtension(path),
            IedName = "IED1",
            SubstationName = "S1"
        }, path);
        AppendLog("新建工程: " + result.Message);
        if (!result.Success)
        {
            StatusText = result.Message;
            return;
        }
        await LoadPathAsync(path);
        StatusText = $"已新建 {kind} 工程";
    }

    /// <summary>把编辑器内存中的修改保存回当前文件。</summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        var result = _edits.Save();
        if (!result.Success && !_edits.State.HasDocument)
        {
            StatusText = result.Message;
            return;
        }
        if (!result.Success)
        {
            // 新建但未指定路径：转「另存为」
            await SaveAsAsync();
            return;
        }
        AppendLog("保存: " + result.Message);
        StatusText = "已保存";
        UpdateEditorChrome();
        Editor.Refresh();
        var path = _edits.State.FilePath;
        if (!string.IsNullOrEmpty(path)) await LoadPathAsync(path, resetEditor: false);
    }

    /// <summary>另存为并切换当前文档路径。</summary>
    [RelayCommand]
    private async Task SaveAsAsync()
    {
        var suggested = string.IsNullOrWhiteSpace(SourcePath)
            ? "project.scd" : Path.GetFileName(SourcePath);
        var path = await _files.PickSaveFileAsync("另存为 SCL", suggested, SclFilters());
        if (path is null) return;

        var result = _edits.SaveAs(path);
        AppendLog("另存为: " + result.Message);
        if (!result.Success)
        {
            StatusText = result.Message;
            return;
        }
        UpdateEditorChrome();
        Editor.Refresh();
        await LoadPathAsync(path, resetEditor: false);
        StatusText = "已另存为 " + Path.GetFileName(path);
    }

    /// <summary>撤销编辑器中的上一步修改（需保存后才会写盘）。</summary>
    [RelayCommand]
    private void Undo()
    {
        var result = _edits.Undo();
        StatusText = result.Message;
        AppendLog("撤销: " + result.Message);
        Editor.Refresh();
        UpdateEditorChrome();
    }

    /// <summary>重做被撤销的修改（需保存后才会写盘）。</summary>
    [RelayCommand]
    private void Redo()
    {
        var result = _edits.Redo();
        StatusText = result.Message;
        AppendLog("重做: " + result.Message);
        Editor.Refresh();
        UpdateEditorChrome();
    }

    /// <summary>工具栏「模板校验」：切到校验插件并执行 ValidateTemplates。</summary>
    [RelayCommand]
    private void ValidateTemplatesProject()
    {
        if (!EnsureCap(Caps.CanEditTemplates, "当前文件类型没有 DataTypeTemplates 可校验")) return;
        PluginGroupIndex = 1;
        SelectedPlugin = EditorPlugins.FirstOrDefault(p => p.PluginKind == EditorPluginKind.TemplateValidate);
        Editor.ValidateTemplatesCommand.Execute(null);
        StatusText = Editor.ResultText;
    }

    /// <summary>工具栏「清理」：切到校验插件并执行 Cleanup。</summary>
    [RelayCommand]
    private void CleanupProject()
    {
        if (!EnsureCap(Caps.CanEditTemplates, "当前文件类型不能清理数据类型模板")) return;
        PluginGroupIndex = 1;
        SelectedPlugin = EditorPlugins.FirstOrDefault(p => p.PluginKind == EditorPluginKind.TemplateValidate);
        Editor.CleanupCommand.Execute(null);
        StatusText = Editor.ResultText;
    }

    /// <summary>按 ExtRef 同步 GSEControl/IEDName（OpenSCD SubscriberInfo）。</summary>
    [RelayCommand]
    private async Task SyncSubscriberInfoAsync()
    {
        if (!EnsureCap(Caps.CanSyncSubscribers, "同步订阅者仅适用于 SCD/CID/IID（ICD 无实例订阅）")) return;
        if (string.IsNullOrWhiteSpace(SourcePath))
        {
            StatusText = "请先打开 SCL 文件";
            return;
        }
        var result = _subscriptions.SyncSubscriberInfo(SourcePath);
        AppendLog("同步订阅者: " + result.Message);
        StatusText = result.Message ?? "";
        if (result.Success) await LoadPathAsync(SourcePath, resetEditor: true);
    }

    /// <summary>导出 Communication 段（OpenSCD ExportCommunication）。</summary>
    [RelayCommand]
    private async Task ExportCommunicationAsync()
    {
        if (!EnsureCap(Caps.CanExportCommunication, "导出通信仅适用于含 Communication 的 SCD/CID/IID/SED")) return;
        if (string.IsNullOrWhiteSpace(SourcePath))
        {
            StatusText = "请先打开 SCL 文件";
            return;
        }
        var path = await _files.PickSaveFileAsync("导出 Communication", "communication.xml",
        [
            new FilePickerFilter { Name = "XML", Extensions = ["xml"] },
            new FilePickerFilter { Name = "所有文件", Extensions = ["*"] }
        ]);
        if (path is null) return;
        var result = _subscriptions.ExportCommunication(SourcePath, path);
        AppendLog("导出通信: " + result.Message);
        StatusText = result.Message ?? "";
    }

    /// <summary>帮助信息写入日志。</summary>
    [RelayCommand]
    private void Help()
    {
        AppendLog("顶栏按 Tab：文件 / 工程 / 校验 / 订阅。左侧先选大类：工作区（合并裁剪）、" +
                  "编辑器（须先打开文件，且按 ICD/SCD/SSD 解锁）、订阅（仅 SCD/CID/IID）。" +
                  "语义对齐 OpenSCD；校验为官方 XSD + RiseClipse。详见 FEATURES.md。");
        StatusText = "帮助信息已输出到运行日志";
    }

    /// <summary>刷新顶栏的编辑器状态摘要（由编辑服务回调）。</summary>
    private void UpdateEditorChrome() => EditorStateSummary = _edits.State.Summary;

    private static string Ext(SclFileKind kind) => kind switch
    {
        SclFileKind.Scd => "scd",
        SclFileKind.Icd => "icd",
        SclFileKind.Cid => "cid",
        SclFileKind.Iid => "iid",
        SclFileKind.Ssd => "ssd",
        SclFileKind.Sed => "sed",
        SclFileKind.Ssed => "ssed",
        _ => "scd"
    };

    private static SclFileKind KindFromPath(string path) =>
        Path.GetExtension(path).TrimStart('.').ToLowerInvariant() switch
        {
            "scd" => SclFileKind.Scd,
            "icd" => SclFileKind.Icd,
            "cid" => SclFileKind.Cid,
            "iid" => SclFileKind.Iid,
            "ssd" => SclFileKind.Ssd,
            "sed" => SclFileKind.Sed,
            "ssed" => SclFileKind.Ssed,
            _ => SclFileKind.Scd
        };
}
