using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SclTrim.Abstractions.Models;
using SclTrim.Abstractions.Services;
using System.Collections.ObjectModel;

namespace SclTrim.Ui.ViewModels;

/// <summary>主界面 ViewModel：编排 SCL 打开、工程操作与清单，仅依赖 Abstractions 服务接口。</summary>
public partial class MainViewModel : ViewModelBase
{
    /// <summary>加载文档摘要与 IED 列表。</summary>
    private readonly ISclDocumentService _documents;
    /// <summary>构建 SCL 浏览树。</summary>
    private readonly ISclBrowseService _browse;
    /// <summary>按选中 IED 裁剪导出。</summary>
    private readonly ISclTrimService _trim;
    /// <summary>多装置文件合并进 SCD。</summary>
    private readonly ISclMergeService _merge;
    /// <summary>IID/CID 回写 SCD。</summary>
    private readonly ISclUpdateService _update;
    /// <summary>规则校验。</summary>
    private readonly ISclValidateService _validate;
    /// <summary>虚端子 ExtRef 列表与 CSV。</summary>
    private readonly ISclVirtualTerminalService _virtualTerminals;
    /// <summary>两文件语义比对。</summary>
    private readonly ISclDiffService _diff;
    /// <summary>IED 重命名与删除。</summary>
    private readonly ISclIedEditService _iedEdit;
    /// <summary>通信/控制块/历史清单。</summary>
    private readonly ISclInventoryService _inventory;
    /// <summary>XSD、深度与 RiseClipse 校验。</summary>
    private readonly ISclSchemaValidateService _schema;
    /// <summary>订阅绑定与地址分配。</summary>
    private readonly ISclBindingService _binding;
    /// <summary>SSD 结构与布局。</summary>
    private readonly ISclSsdService _ssd;
    /// <summary>SED 导入导出。</summary>
    private readonly ISclSedService _sed;
    /// <summary>SLD 单线图。</summary>
    private readonly ISclSldService _sld;
    /// <summary>由 Desktop 注入的文件对话框。</summary>
    private readonly IFilePickerService _files;
    /// <summary>SCL 元素级编辑服务（新建/属性/向导/模板校验/清理/保存/撤销）。</summary>
    private readonly ISclEditService _edits;
    /// <summary>GOOSE/SV 订阅矩阵。</summary>
    private readonly ISclSubscriptionService _subscriptions;
    /// <summary>外来 SCL 互操作门槛（语义+XSD+可选 RiseClipse）。</summary>
    private readonly ISclInteropGateService _interopGate;

    /// <summary>通过构造函数注入全部 Core 服务与可选在线 VM。</summary>
    public MainViewModel(
        ISclDocumentService documents,
        ISclBrowseService browse,
        ISclTrimService trim,
        ISclMergeService merge,
        ISclUpdateService update,
        ISclValidateService validate,
        ISclVirtualTerminalService virtualTerminals,
        ISclDiffService diff,
        ISclIedEditService iedEdit,
        ISclInventoryService inventory,
        ISclSchemaValidateService schema,
        ISclBindingService binding,
        ISclSsdService ssd,
        ISclSedService sed,
        ISclSldService sld,
        IFilePickerService files,
        ISclEditService edits,
        ISclSubscriptionService subscriptions,
        ISclInteropGateService interopGate,
        OnlineViewModel? online = null)
    {
        _documents = documents;
        _browse = browse;
        _trim = trim;
        _merge = merge;
        _update = update;
        _validate = validate;
        _virtualTerminals = virtualTerminals;
        _diff = diff;
        _iedEdit = iedEdit;
        _inventory = inventory;
        _schema = schema;
        _binding = binding;
        _ssd = ssd;
        _sed = sed;
        _sld = sld;
        _files = files;
        _edits = edits;
        _subscriptions = subscriptions;
        _interopGate = interopGate;
        Sld = new SldCanvasViewModel(_sld, () => string.IsNullOrWhiteSpace(SourcePath) ? null : SourcePath);
        Online = online;
        Editor = new EditorViewModel(_edits, AppendLog, UpdateEditorChrome);
        Binding = new BindingMatrixViewModel(_subscriptions,
            () => string.IsNullOrWhiteSpace(SourcePath) ? null : SourcePath,
            AppendLog,
            async p => await LoadPathAsync(p, resetEditor: true));
        RefreshEditorPlugins();
    }

    /// <summary>单线图编辑 VM（子画布）。</summary>
    public SldCanvasViewModel Sld { get; }
    /// <summary>在线 MMS VM；Desktop 注入，未注入则为 null。</summary>
    public OnlineViewModel? Online { get; }
    /// <summary>UI 是否显示在线选项卡。</summary>
    public bool HasOnline => Online is not null;

    /// <summary>当前文件中的 IED 列表。</summary>
    public ObservableCollection<IedItemViewModel> Ieds { get; } = [];
    /// <summary>SCL 结构树根（单根包装）。</summary>
    public ObservableCollection<TreeNodeViewModel> TreeRoots { get; } = [];
    /// <summary>校验结果列表。</summary>
    public ObservableCollection<ValidationItemViewModel> Findings { get; } = [];
    /// <summary>虚端子 ExtRef 表。</summary>
    public ObservableCollection<ExtRefItemViewModel> ExtRefs { get; } = [];
    /// <summary>待合并的装置文件路径。</summary>
    public ObservableCollection<string> MergeSources { get; } = [];
    /// <summary>文件比对差异行。</summary>
    public ObservableCollection<DiffItemViewModel> DiffEntries { get; } = [];
    /// <summary>通信地址清单。</summary>
    public ObservableCollection<CommItemViewModel> CommRows { get; } = [];
    /// <summary>控制块清单。</summary>
    public ObservableCollection<ControlBlockItemViewModel> ControlBlocks { get; } = [];
    /// <summary>Header 历史记录。</summary>
    public ObservableCollection<HistoryItemViewModel> HistoryItems { get; } = [];
    /// <summary>可订阅的发布控制块。</summary>
    public ObservableCollection<PublishableItemViewModel> Publishables { get; } = [];
    /// <summary>SSD 布局预览矩形。</summary>
    public ObservableCollection<SsdBoxViewModel> SsdBoxes { get; } = [];

    /// <summary>当前打开的 SCL 完整路径。</summary>
    [ObservableProperty] private string _sourcePath = "";
    /// <summary>标题栏/摘要区的文档信息字符串。</summary>
    [ObservableProperty] private string _documentInfo = "";
    /// <summary>状态栏短消息。</summary>
    [ObservableProperty] private string _statusText = "就绪";
    /// <summary>底部日志文本（追加带时间戳行）。</summary>
    [ObservableProperty] private string _logText = "";
    /// <summary>长耗时操作进行中。</summary>
    [ObservableProperty] private bool _isBusy;
    /// <summary>IED 列表筛选关键字。</summary>
    [ObservableProperty] private string _filterText = "";
    /// <summary>当前 SCL 文件类型。</summary>
    [ObservableProperty] private SclFileKind? _currentKind;
    /// <summary>依文件类型决定各功能是否可用。</summary>
    [ObservableProperty] private SclWorkspaceCapabilities _caps = SclWorkspaceCapabilities.None;
    /// <summary>主选项卡索引（打开新文件时归零）。</summary>
    [ObservableProperty] private int _workspaceTabIndex;

    /// <summary>最近一次互操作门槛摘要。</summary>
    [ObservableProperty] private string _interopGateSummary = "未校验：请先打开文件并跑互操作门槛。";

    /// <summary>语义+XSD（及已跑的 RiseClipse）均无错误。</summary>
    [ObservableProperty] private bool _interopGatePassed;

    /// <summary>语义无错误（XSD 仍可能失败）。</summary>
    [ObservableProperty] private bool _interopSemanticPassed;

    /// <summary>门槛评估时是否包含 RiseClipse。</summary>
    [ObservableProperty] private bool _includeRiseClipseOnGate;

    /// <summary>XSD/RiseClipse 未过时仍允许合并/裁剪（语义错误不可放行）。</summary>
    [ObservableProperty] private bool _forceEngineeringDespiteSchema;

    /// <summary>是否允许合并/裁剪/回写。未打开文件时仍可合并（对各源文件单独跑门槛）。</summary>
    public bool CanRunEngineering =>
        !Caps.HasDocument
        || (InteropSemanticPassed && (InteropGatePassed || ForceEngineeringDespiteSchema));

    /// <summary>写回时是否追加 Header 历史项。</summary>
    [ObservableProperty] private bool _appendHistory = true;
    /// <summary>裁剪时保留 GOOSE/SV 对端。</summary>
    [ObservableProperty] private bool _includeGooseSvPartners = true;
    /// <summary>裁剪时嵌入对端 IED 片段。</summary>
    [ObservableProperty] private bool _includePartnerIedSnippets = true;
    /// <summary>裁剪后删除未引用 DataType。</summary>
    [ObservableProperty] private bool _pruneUnusedDataTypes = true;
    /// <summary>裁剪时保留 Substation 绑定。</summary>
    [ObservableProperty] private bool _includeSubstationBindings = true;

    /// <summary>合并目标 SCD 路径。</summary>
    [ObservableProperty] private string _mergeTargetPath = "";
    /// <summary>合并时同名 IED 是否覆盖。</summary>
    [ObservableProperty] private bool _replaceExistingIed = true;
    /// <summary>合并 Communication 段。</summary>
    [ObservableProperty] private bool _mergeCommunication = true;
    /// <summary>合并 DataTypeTemplates。</summary>
    [ObservableProperty] private bool _mergeDataTypes = true;

    /// <summary>回写用的 IID/CID 源路径。</summary>
    [ObservableProperty] private string _updateSourcePath = "";

    /// <summary>比对右侧文件路径。</summary>
    [ObservableProperty] private string _diffRightPath = "";
    /// <summary>重命名：原 IED 名。</summary>
    [ObservableProperty] private string _renameOldName = "";
    /// <summary>重命名：新 IED 名。</summary>
    [ObservableProperty] private string _renameNewName = "";

    /// <summary>绑定：订阅方 IED。</summary>
    [ObservableProperty] private string _bindSubscriberIed = "";
    /// <summary>绑定：订阅方 LD 实例。</summary>
    [ObservableProperty] private string _bindSubscriberLd = "PROT";
    /// <summary>绑定：发布方 IED。</summary>
    [ObservableProperty] private string _bindPublisherIed = "";
    /// <summary>绑定：发布方 LD 实例。</summary>
    [ObservableProperty] private string _bindPublisherLd = "PROT";
    /// <summary>绑定：控制块名。</summary>
    [ObservableProperty] private string _bindControlName = "";
    /// <summary>绑定：GOOSE 或 SV。</summary>
    [ObservableProperty] private string _bindServiceType = "GOOSE";

    /// <summary>新建 VL 时使用的名称。</summary>
    [ObservableProperty] private string _ssdVlName = "V1";
    /// <summary>新建间隔名称。</summary>
    [ObservableProperty] private string _ssdBayName = "Bay1";
    /// <summary>上次导出/选择的 SED 路径。</summary>
    [ObservableProperty] private string _sedPath = "";
    /// <summary>SSD 布局摘要文本。</summary>
    [ObservableProperty] private string _ssdLayoutSummary = "";

    /// <summary>经 <see cref="FilterText"/> 过滤后的 IED 枚举（供列表绑定）。</summary>
    public IEnumerable<IedItemViewModel> FilteredIeds =>
        string.IsNullOrWhiteSpace(FilterText)
            ? Ieds
            : Ieds.Where(i =>
                i.Name.Contains(FilterText, StringComparison.OrdinalIgnoreCase) ||
                i.Desc.Contains(FilterText, StringComparison.OrdinalIgnoreCase) ||
                i.Manufacturer.Contains(FilterText, StringComparison.OrdinalIgnoreCase));

    /// <summary>筛选文本变化时通知 <see cref="FilteredIeds"/> 刷新。</summary>
    partial void OnFilterTextChanged(string value) => OnPropertyChanged(nameof(FilteredIeds));

    /// <summary>弹出打开对话框并加载所选 SCL。</summary>
    [RelayCommand]
    private async Task OpenAsync()
    {
        var path = await _files.PickOpenFileAsync("打开 SCL 文件", SclFilters());
        if (path is null) return;
        await LoadPathAsync(path);
    }

    /// <summary>加载指定路径的 SCL，并按能力位刷新各子面板数据。</summary>
    /// <param name="path">SCL 文件路径。</param>
    public async Task LoadPathAsync(string path, bool resetEditor = true)
    {
        try
        {
            IsBusy = true;
            StatusText = "正在解析…";
            AppendLog($"打开: {path}");

            var summary = await _documents.LoadAsync(path);
            var tree = await _browse.BuildTreeAsync(path);
            // 让元素编辑服务与当前文档同步；保存/另存后刷新时不重置撤销栈。
            if (resetEditor)
            {
                var editOpen = await _edits.OpenAsync(path);
                if (!editOpen.Success) AppendLog("编辑器: " + editOpen.Message);
            }

            SourcePath = summary.FilePath;
            // 据 SclFileKind 计算 Caps，决定后续面板是否加载/清空
            ApplyKind(summary.Kind);
            MergeTargetPath = summary.Kind is SclFileKind.Scd or SclFileKind.Unknown
                ? summary.FilePath
                : MergeTargetPath;

            Ieds.Clear();
            foreach (var ied in summary.Ieds)
                Ieds.Add(new IedItemViewModel(ied));
            OnPropertyChanged(nameof(FilteredIeds));

            TreeRoots.Clear();
            TreeRoots.Add(new TreeNodeViewModel(tree));

            DocumentInfo =
                $"{summary.Kind} | Header {summary.HeaderId} v{summary.HeaderVersion}/{summary.HeaderRevision} | " +
                $"IED {summary.Ieds.Count} | SubNetwork {summary.SubNetworkCount} | {FormatSize(summary.FileSizeBytes)}";
            StatusText = $"已加载 {Caps.KindLabel}（{summary.Ieds.Count} 个 IED）";
            AppendLog(DocumentInfo);
            AppendLog(Caps.AllowedSummary);

            // 能力门控：不支持的功能清空集合，避免展示错误类型的数据
            if (Caps.CanExtRef) await RefreshExtRefsAsync();
            else ExtRefs.Clear();
            if (Caps.CanValidate) await RefreshValidationAsync();
            else ResetInteropGate("当前类型不跑互操作门槛");
            if (Caps.CanInventory)
            {
                RefreshInventory();
                HistoryItems.Clear();
                foreach (var h in _inventory.ListHistory(path))
                    HistoryItems.Add(new HistoryItemViewModel(h));
            }
            else
            {
                CommRows.Clear();
                ControlBlocks.Clear();
                HistoryItems.Clear();
            }

            if (Caps.CanBind) RefreshPublishables();
            else Publishables.Clear();

            if (Caps.CanSsdEdit) RefreshSsdLayout();
            else
            {
                SsdBoxes.Clear();
                SsdLayoutSummary = "";
            }

            if (Caps.CanSld) Sld.Load();
            Editor.Refresh();
            Binding.Reload();
            UpdateEditorChrome();
        }
        catch (Exception ex)
        {
            StatusText = "加载失败";
            AppendLog("错误: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>对当前筛选结果中的 IED 全部勾选。</summary>
    [RelayCommand]
    private void SelectAll()
    {
        foreach (var i in FilteredIeds) i.IsSelected = true;
    }

    /// <summary>取消当前筛选结果中所有 IED 勾选。</summary>
    [RelayCommand]
    private void SelectNone()
    {
        foreach (var i in FilteredIeds) i.IsSelected = false;
    }

    /// <summary>将当前打开的装置文件路径加入合并源列表。</summary>
    [RelayCommand]
    private void AddCurrentAsMergeSource()
    {
        if (!Caps.IsDeviceFile || string.IsNullOrWhiteSpace(SourcePath)) return;
        if (!MergeSources.Contains(SourcePath, StringComparer.OrdinalIgnoreCase))
            MergeSources.Add(SourcePath);
        StatusText = "已将当前装置文件加入合并源";
    }

    /// <summary>按勾选 IED 裁剪并另存为 CID/ICD/SCD。</summary>
    [RelayCommand]
    private async Task ExportTrimAsync()
    {
        if (!EnsureCap(Caps.CanTrim, "当前文件类型不支持裁剪（需要 SCD/ICD/IID/CID）")) return;
        if (!EnsureEngineeringGate("裁剪")) return;
        var selected = Ieds.Where(i => i.IsSelected).Select(i => i.Name).ToList();
        if (selected.Count == 0) { StatusText = "请至少勾选一个 IED"; return; }
        if (string.IsNullOrWhiteSpace(SourcePath)) { StatusText = "请先打开文件"; return; }

        var suggested = selected.Count == 1 ? $"{selected[0]}.cid" : "trimmed.cid";
        var output = await _files.PickSaveFileAsync("导出裁剪结果", suggested,
        [
            new FilePickerFilter { Name = "CID", Extensions = ["cid"] },
            new FilePickerFilter { Name = "ICD", Extensions = ["icd"] },
            new FilePickerFilter { Name = "SCD", Extensions = ["scd"] }
        ]);
        if (output is null) return;

        await RunBusyAsync("正在裁剪…", async progress =>
        {
            var result = await _trim.TrimAsync(SourcePath, new TrimOptions
            {
                SelectedIedNames = selected,
                OutputPath = output,
                OutputKind = GuessKind(output),
                AppendHistory = AppendHistory,
                IncludeGooseSvPartners = IncludeGooseSvPartners,
                IncludePartnerIedSnippets = IncludePartnerIedSnippets,
                PruneUnusedDataTypes = PruneUnusedDataTypes,
                IncludeSubstationBindings = IncludeSubstationBindings
            }, progress);

            ReportResult(result.Success, result.Message, result.Warnings,
                result.Success
                    ? $"输出: {result.OutputPath} ({FormatSize(result.OutputSizeBytes)}) | IED {result.KeptIedCount} | 对端 {result.KeptPartnerIedCount} | 类型 {result.KeptDataTypeCount}"
                    : null);
        });
    }

    /// <summary>选择合并目标 SCD 路径。</summary>
    [RelayCommand]
    private async Task PickMergeTargetAsync()
    {
        var path = await _files.PickOpenFileAsync("选择目标 SCD（可不存在则稍后另存）",
        [
            new FilePickerFilter { Name = "SCD", Extensions = ["scd"] },
            new FilePickerFilter { Name = "SCL", Extensions = ["scd", "xml"] }
        ]);
        if (path is not null)
            MergeTargetPath = path;
    }

    /// <summary>向合并源列表添加一个 ICD/IID/CID 文件。</summary>
    [RelayCommand]
    private async Task AddMergeSourcesAsync()
    {
        var path = await _files.PickOpenFileAsync("添加装置文件 ICD/IID/CID",
        [
            new FilePickerFilter { Name = "装置 SCL", Extensions = ["icd", "iid", "cid"] },
            new FilePickerFilter { Name = "所有 SCL", Extensions = ["icd", "iid", "cid", "scd", "xml"] }
        ]);
        if (path is null) return;
        if (!MergeSources.Contains(path, StringComparer.OrdinalIgnoreCase))
            MergeSources.Add(path);
    }

    /// <summary>清空合并源列表。</summary>
    [RelayCommand]
    private void ClearMergeSources() => MergeSources.Clear();

    /// <summary>将合并源写入目标 SCD 并重新加载输出文件。</summary>
    [RelayCommand]
    private async Task MergeAsync()
    {
        if (MergeSources.Count == 0) { StatusText = "请添加要合并的 ICD/IID/CID"; return; }
        if (!string.IsNullOrWhiteSpace(SourcePath) && Caps.CanValidate && !EnsureEngineeringGate("合并（当前文件）"))
            return;

        foreach (var src in MergeSources.ToList())
        {
            InteropGateResult gate;
            try
            {
                gate = await _interopGate.EvaluateAsync(src, new InteropGateOptions
                {
                    IncludeRiseClipse = IncludeRiseClipseOnGate
                });
            }
            catch (Exception ex)
            {
                StatusText = "合并源无法校验: " + Path.GetFileName(src);
                AppendLog(ex.Message);
                return;
            }

            if (!gate.AllowsEngineering(ForceEngineeringDespiteSchema))
            {
                ApplyInteropGate(gate);
                WorkspaceTabIndex = 0;
                StatusText = $"合并已拦截，源文件未过门槛: {Path.GetFileName(src)}。{gate.Summary}";
                AppendLog(StatusText);
                return;
            }

            AppendLog($"合并源门槛: {Path.GetFileName(src)} — {gate.Summary}");
        }

        var target = MergeTargetPath;
        if (string.IsNullOrWhiteSpace(target))
        {
            target = await _files.PickSaveFileAsync("新建/保存目标 SCD", "station.scd",
            [
                new FilePickerFilter { Name = "SCD", Extensions = ["scd"] }
            ]);
            if (target is null) return;
            MergeTargetPath = target;
        }

        var output = await _files.PickSaveFileAsync("合并输出 SCD",
            Path.GetFileName(target),
            [new FilePickerFilter { Name = "SCD", Extensions = ["scd"] }]);
        if (output is null) return;

        await RunBusyAsync("正在合并…", async progress =>
        {
            var result = await _merge.MergeAsync(new MergeOptions
            {
                TargetScdPath = target,
                SourcePaths = MergeSources.ToList(),
                OutputPath = output,
                ReplaceExistingIed = ReplaceExistingIed,
                MergeCommunication = MergeCommunication,
                MergeDataTypeTemplates = MergeDataTypes,
                AppendHistory = AppendHistory
            }, progress);

            ReportResult(result.Success, result.Message, result.Warnings,
                result.Success ? $"输出: {result.OutputPath}" : null);

            if (result.Success && result.OutputPath is not null)
                await LoadPathAsync(result.OutputPath);
        });
    }

    /// <summary>选择用于回写的 IID/CID 源文件。</summary>
    [RelayCommand]
    private async Task PickUpdateSourceAsync()
    {
        var path = await _files.PickOpenFileAsync("选择要回写的 IID/CID",
        [
            new FilePickerFilter { Name = "IID/CID", Extensions = ["iid", "cid"] },
            new FilePickerFilter { Name = "SCL", Extensions = ["iid", "cid", "icd", "xml"] }
        ]);
        if (path is not null)
            UpdateSourcePath = path;
    }

    /// <summary>将装置文件中的 IED 合并进当前 SCD。</summary>
    [RelayCommand]
    private async Task UpdateAsync()
    {
        if (!EnsureCap(Caps.CanUpdate, "回写仅适用于已打开的 SCD")) return;
        if (string.IsNullOrWhiteSpace(SourcePath)) { StatusText = "请先打开目标 SCD"; return; }
        if (string.IsNullOrWhiteSpace(UpdateSourcePath)) { StatusText = "请选择 IID/CID"; return; }
        if (!EnsureEngineeringGate("回写")) return;

        var output = await _files.PickSaveFileAsync("回写输出 SCD",
            Path.GetFileName(SourcePath),
            [new FilePickerFilter { Name = "SCD", Extensions = ["scd"] }]);
        if (output is null) return;

        await RunBusyAsync("正在回写…", async progress =>
        {
            var result = await _update.UpdateAsync(new UpdateOptions
            {
                TargetScdPath = SourcePath,
                SourceIedPath = UpdateSourcePath,
                OutputPath = output,
                AppendHistory = AppendHistory
            }, progress);

            ReportResult(result.Success, result.Message, result.Warnings,
                result.Success ? $"已更新 {result.UpdatedIedName} → {result.OutputPath}" : null);

            if (result.Success && result.OutputPath is not null)
                await LoadPathAsync(result.OutputPath);
        });
    }

    /// <summary>重新运行规则校验。</summary>
    [RelayCommand]
    private async Task ValidateAsync() => await RefreshValidationAsync();

    /// <summary>重新加载虚端子表。</summary>
    [RelayCommand]
    private async Task ReloadExtRefsAsync() => await RefreshExtRefsAsync();

    /// <summary>将虚端子导出为 CSV。</summary>
    [RelayCommand]
    private async Task ExportExtRefsAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) { StatusText = "请先打开文件"; return; }
        var csv = await _files.PickSaveFileAsync("导出虚端子 CSV", "extrefs.csv",
        [
            new FilePickerFilter { Name = "CSV", Extensions = ["csv"] }
        ]);
        if (csv is null) return;

        try
        {
            var path = _virtualTerminals.ExportCsv(SourcePath, csv);
            StatusText = "虚端子已导出";
            AppendLog("CSV: " + path);
        }
        catch (Exception ex)
        {
            StatusText = "导出失败";
            AppendLog("错误: " + ex.Message);
        }
    }

    /// <summary>跑互操作门槛（语义 + XSD + 可选 RiseClipse）并刷新发现项。</summary>
    private async Task RefreshValidationAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        try
        {
            var result = await _interopGate.EvaluateAsync(SourcePath, new InteropGateOptions
            {
                IncludeRiseClipse = IncludeRiseClipseOnGate
            });
            ApplyInteropGate(result);
        }
        catch (Exception ex)
        {
            ResetInteropGate("门槛评估异常: " + ex.Message);
            AppendLog("校验异常: " + ex.Message);
        }
    }

    /// <summary>把门槛结果铺到发现表与状态。</summary>
    private void ApplyInteropGate(InteropGateResult result)
    {
        Findings.Clear();
        foreach (var f in result.Findings)
            Findings.Add(new ValidationItemViewModel(f));
        InteropGateSummary = result.Summary;
        InteropGatePassed = result.Passed;
        InteropSemanticPassed = result.SemanticPassed;
        StatusText = result.Summary;
        AppendLog(result.Summary);
        if (!result.Passed && result.SemanticPassed && !ForceEngineeringDespiteSchema)
            AppendLog("XSD/RiseClipse 未过：合并/裁剪/回写已拦截。勾选「强制工程操作」可仅放行模式层问题，语义错误不能放行。");
        OnPropertyChanged(nameof(CanRunEngineering));
        NotifyPluginHints();
    }

    /// <summary>清空门槛状态。</summary>
    private void ResetInteropGate(string reason)
    {
        InteropGateSummary = reason;
        InteropGatePassed = false;
        InteropSemanticPassed = false;
        OnPropertyChanged(nameof(CanRunEngineering));
        NotifyPluginHints();
    }

    /// <summary>合并/裁剪/回写前检查门槛；未过则切到查阅页。</summary>
    private bool EnsureEngineeringGate(string action)
    {
        if (!Caps.HasDocument) return true;
        if (CanRunEngineering) return true;
        WorkspaceTabIndex = 0;
        SelectedPlugin = EditorPlugins.FirstOrDefault(p => p.Mode == EditorPluginMode.Workflow);
        var msg = InteropSemanticPassed
            ? $"{action}已拦截：XSD/RiseClipse 未通过。请先修正，或勾选「强制工程操作」。"
            : $"{action}已拦截：请先打开文件并点「互操作校验」；语义错误必须先改文件。";
        StatusText = msg;
        AppendLog(msg);
        return false;
    }

    /// <summary>导出当前门槛报告。</summary>
    [RelayCommand]
    private async Task ExportInteropReportAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) { StatusText = "请先打开文件"; return; }
        var path = await _files.PickSaveFileAsync("导出互操作门槛报告", "interop_gate.txt",
        [
            new FilePickerFilter { Name = "文本", Extensions = ["txt"] }
        ]);
        if (path is null) return;
        var result = await _interopGate.EvaluateAsync(SourcePath, new InteropGateOptions
        {
            IncludeRiseClipse = IncludeRiseClipseOnGate
        });
        ApplyInteropGate(result);
        await File.WriteAllTextAsync(path, _interopGate.FormatReport(result));
        StatusText = "已导出互操作门槛报告";
        AppendLog("报告: " + path);
    }

    partial void OnForceEngineeringDespiteSchemaChanged(bool value)
    {
        OnPropertyChanged(nameof(CanRunEngineering));
        NotifyPluginHints();
    }

    partial void OnInteropGatePassedChanged(bool value)
    {
        OnPropertyChanged(nameof(CanRunEngineering));
        NotifyPluginHints();
    }

    partial void OnInteropSemanticPassedChanged(bool value)
    {
        OnPropertyChanged(nameof(CanRunEngineering));
        NotifyPluginHints();
    }

    /// <summary>刷新 <see cref="ExtRefs"/>。</summary>
    private async Task RefreshExtRefsAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        try
        {
            var list = await _virtualTerminals.ListExtRefsAsync(SourcePath);
            ExtRefs.Clear();
            foreach (var e in list)
                ExtRefs.Add(new ExtRefItemViewModel(e));
        }
        catch (Exception ex)
        {
            AppendLog("虚端子解析失败: " + ex.Message);
        }
    }

    /// <summary>刷新通信表与控制块表（不处理历史，由 LoadPath 填充 History）。</summary>
    private void RefreshInventory()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        CommRows.Clear();
        foreach (var c in _inventory.ListCommunication(SourcePath))
            CommRows.Add(new CommItemViewModel(c));
        ControlBlocks.Clear();
        foreach (var c in _inventory.ListControlBlocks(SourcePath))
            ControlBlocks.Add(new ControlBlockItemViewModel(c));
    }

    /// <summary>选择比对右侧 SCL 文件。</summary>
    [RelayCommand]
    private async Task PickDiffRightAsync()
    {
        var path = await _files.PickOpenFileAsync("选择要比对的 SCL", SclFilters());
        if (path is not null) DiffRightPath = path;
    }

    /// <summary>比较当前文件与右侧文件的语义差异。</summary>
    [RelayCommand]
    private async Task CompareAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) { StatusText = "请先打开左侧（当前）文件"; return; }
        if (string.IsNullOrWhiteSpace(DiffRightPath)) { StatusText = "请选择右侧比对文件"; return; }

        await RunBusyAsync("正在比对…", async _ =>
        {
            var result = await _diff.CompareAsync(SourcePath, DiffRightPath);
            DiffEntries.Clear();
            foreach (var e in result.Entries)
                DiffEntries.Add(new DiffItemViewModel(e));
            StatusText = result.IsIdentical
                ? "两文件语义一致"
                : $"差异 {result.Entries.Count}（+{result.AddedCount} / -{result.RemovedCount} / ~{result.ChangedCount}）";
            AppendLog(StatusText);
        });
    }

    /// <summary>重命名 IED 并另存 SCL。</summary>
    [RelayCommand]
    private async Task RenameIedAsync()
    {
        if (!EnsureCap(Caps.CanIedEdit, "当前文件类型不支持 IED 编辑")) return;
        if (string.IsNullOrWhiteSpace(SourcePath)) { StatusText = "请先打开文件"; return; }
        if (string.IsNullOrWhiteSpace(RenameOldName) || string.IsNullOrWhiteSpace(RenameNewName))
        {
            StatusText = "请填写新旧 IED 名称";
            return;
        }

        var output = await _files.PickSaveFileAsync("重命名输出", Path.GetFileName(SourcePath),
            [new FilePickerFilter { Name = "SCL", Extensions = ["scd", "icd", "cid", "iid", "xml"] }]);
        if (output is null) return;

        await RunBusyAsync("正在重命名…", async _ =>
        {
            var result = await _iedEdit.RenameAsync(new RenameIedOptions
            {
                SourcePath = SourcePath,
                OldName = RenameOldName,
                NewName = RenameNewName,
                OutputPath = output,
                AppendHistory = AppendHistory
            });
            ReportResult(result.Success, result.Message, result.Warnings, result.OutputPath);
            if (result.Success && result.OutputPath is not null)
                await LoadPathAsync(result.OutputPath);
        });
    }

    /// <summary>从 SCD 删除勾选的 IED。</summary>
    [RelayCommand]
    private async Task RemoveSelectedIedsAsync()
    {
        if (!EnsureCap(Caps.CanRemoveIeds, "删除 IED 仅适用于 SCD")) return;
        if (string.IsNullOrWhiteSpace(SourcePath)) { StatusText = "请先打开文件"; return; }
        var names = Ieds.Where(i => i.IsSelected).Select(i => i.Name).ToList();
        if (names.Count == 0) { StatusText = "请在「装置工程→裁剪」勾选要删除的 IED"; return; }

        var output = await _files.PickSaveFileAsync("删除 IED 后输出", Path.GetFileName(SourcePath),
            [new FilePickerFilter { Name = "SCD", Extensions = ["scd"] }]);
        if (output is null) return;

        await RunBusyAsync("正在删除 IED…", async _ =>
        {
            var result = await _iedEdit.RemoveAsync(new RemoveIedOptions
            {
                SourcePath = SourcePath,
                IedNames = names,
                OutputPath = output,
                AppendHistory = AppendHistory
            });
            ReportResult(result.Success, result.Message, result.Warnings, result.OutputPath);
            if (result.Success && result.OutputPath is not null)
                await LoadPathAsync(result.OutputPath);
        });
    }

    /// <summary>导出通信地址 CSV。</summary>
    [RelayCommand]
    private async Task ExportCommCsvAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        var csv = await _files.PickSaveFileAsync("导出通信清单", "communication.csv",
            [new FilePickerFilter { Name = "CSV", Extensions = ["csv"] }]);
        if (csv is null) return;
        var path = _inventory.ExportCommunicationCsv(SourcePath, csv);
        StatusText = "通信清单已导出";
        AppendLog(path);
    }

    /// <summary>导出控制块 CSV。</summary>
    [RelayCommand]
    private async Task ExportControlCsvAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        var csv = await _files.PickSaveFileAsync("导出控制块清单", "controlblocks.csv",
            [new FilePickerFilter { Name = "CSV", Extensions = ["csv"] }]);
        if (csv is null) return;
        var path = _inventory.ExportControlBlocksCsv(SourcePath, csv);
        StatusText = "控制块清单已导出";
        AppendLog(path);
    }

    /// <summary>包装长操作：置忙、转发进度到日志并统一异常处理。</summary>
    private async Task RunBusyAsync(string status, Func<IProgress<string>, Task> action)
    {
        try
        {
            IsBusy = true;
            StatusText = status;
            var progress = new Progress<string>(msg =>
            {
                StatusText = msg;
                AppendLog(msg);
            });
            await action(progress);
        }
        catch (Exception ex)
        {
            StatusText = "操作异常";
            AppendLog("异常: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>将服务操作结果写入状态栏与日志。</summary>
    private void ReportResult(bool success, string? message, IReadOnlyList<string> warnings, string? detail)
    {
        StatusText = success ? (message ?? "完成") : ("失败: " + message);
        if (detail is not null) AppendLog(detail);
        else if (!success) AppendLog("失败: " + message);
        foreach (var w in warnings) AppendLog("警告: " + w);
    }

    /// <summary>设置当前文件类型并重建工作区能力位与选项卡索引。</summary>
    private void ApplyKind(SclFileKind kind)
    {
        CurrentKind = kind;
        Caps = SclWorkspaceCapabilities.For(kind);
        WorkspaceTabIndex = 0;
        OnPropertyChanged(nameof(CanRunEngineering));
        RefreshEditorPlugins(keepSelection: true);
        NotifyPluginHints();
    }

    /// <summary>能力不满足时提示并返回 false。</summary>
    private bool EnsureCap(bool allowed, string message)
    {
        if (allowed) return true;
        StatusText = message;
        AppendLog(message);
        return false;
    }

    /// <summary>向 <see cref="LogText"/> 追加一行带时间戳的日志。</summary>
    private void AppendLog(string line)
    {
        var stamp = DateTime.Now.ToString("HH:mm:ss");
        LogText = string.IsNullOrEmpty(LogText)
            ? $"[{stamp}] {line}"
            : LogText + Environment.NewLine + $"[{stamp}] {line}";
    }

    /// <summary>打开 SCL 对话框的默认过滤器。</summary>
    private static IReadOnlyList<FilePickerFilter> SclFilters() =>
    [
        new FilePickerFilter { Name = "IEC 61850 SCL", Extensions = ["scd", "icd", "cid", "iid", "ssd", "sed", "ssed", "scl", "xml"] },
        new FilePickerFilter { Name = "所有文件", Extensions = ["*"] }
    ];

    /// <summary>将字节数格式化为 B/KB/MB 显示。</summary>
    private static string FormatSize(long bytes) =>
        bytes < 1024 ? $"{bytes} B" :
        bytes < 1024 * 1024 ? $"{bytes / 1024.0:F1} KB" :
        $"{bytes / (1024.0 * 1024):F2} MB";

    /// <summary>由输出文件扩展名推断 SCL 类型。</summary>
    private static SclFileKind GuessKind(string path) =>
        Path.GetExtension(path).TrimStart('.').ToLowerInvariant() switch
        {
            "cid" => SclFileKind.Cid,
            "icd" => SclFileKind.Icd,
            "scd" => SclFileKind.Scd,
            "iid" => SclFileKind.Iid,
            _ => SclFileKind.Cid
        };
}
