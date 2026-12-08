using CommunityToolkit.Mvvm.Input;
using SclTrim.Abstractions.Services;

namespace SclTrim.Ui.ViewModels;

/// <summary><see cref="MainViewModel"/> 的进阶命令：XSD/RiseClipse、绑定、SSD、SED 等。</summary>
public partial class MainViewModel
{
    /// <summary>仅 XSD 结构校验（不跑完整语义规则）。</summary>
    [RelayCommand]
    private async Task ValidateSchemaAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        await RunBusyAsync("XSD 校验…", async _ =>
        {
            var result = await Task.Run(() => _schema.ValidateSchema(SourcePath));
            Findings.Clear();
            foreach (var f in result.Findings)
                Findings.Add(new ValidationItemViewModel(f));
            StatusText = result.IsValid ? "XSD 结构校验通过" : $"XSD 错误 {result.ErrorCount}";
            AppendLog(StatusText);
        });
    }

    /// <summary>深度语义校验（类型、引用等）。</summary>
    [RelayCommand]
    private async Task ValidateDeepAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        await RunBusyAsync("深度语义校验…", async _ =>
        {
            var result = await Task.Run(() => _schema.ValidateDeep(SourcePath));
            Findings.Clear();
            foreach (var f in result.Findings)
                Findings.Add(new ValidationItemViewModel(f));
            StatusText = result.IsValid
                ? $"深度校验通过（警告 {result.WarningCount}）"
                : $"深度校验：错误 {result.ErrorCount}，警告 {result.WarningCount}";
            AppendLog(StatusText);
        });
    }

    /// <summary>调用外部 RiseClipse JAR 校验（未配置则跳过）。</summary>
    [RelayCommand]
    private async Task ValidateRiseClipseAsync()
    {
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        await RunBusyAsync("RiseClipse…", async _ =>
        {
            var result = await _schema.ValidateWithRiseClipseAsync(SourcePath, new RiseClipseOptions());
            Findings.Clear();
            foreach (var f in result.Findings)
                Findings.Add(new ValidationItemViewModel(f));
            StatusText = result.Findings.Any(f => f.Code == "RISECLIPSE_SKIP")
                ? "未配置 RiseClipse JAR（见 FEATURES.md）"
                : $"RiseClipse 输出 {result.Findings.Count} 条";
            AppendLog(StatusText);
        });
    }

    /// <summary>刷新可发布的 GOOSE/SV 控制块列表（绑定向导用）。</summary>
    [RelayCommand]
    private void RefreshPublishables()
    {
        Publishables.Clear();
        if (!Caps.CanBind || string.IsNullOrWhiteSpace(SourcePath)) return;
        foreach (var p in _binding.ListPublishableControls(SourcePath))
            Publishables.Add(new PublishableItemViewModel(p));
    }

    /// <summary>为订阅方 IED 写入 ExtRef/Inputs 绑定。</summary>
    [RelayCommand]
    private async Task BindSubscriptionAsync()
    {
        if (!EnsureCap(Caps.CanBind, "绑定仅适用于 SCD/CID/IID")) return;
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        var output = await _files.PickSaveFileAsync("绑定输出", Path.GetFileName(SourcePath),
            [new FilePickerFilter { Name = "SCD", Extensions = ["scd"] }]);
        if (output is null) return;

        await RunBusyAsync("写入订阅…", async _ =>
        {
            var result = await _binding.BindAsync(new BindSubscriptionOptions
            {
                SourcePath = SourcePath,
                OutputPath = output,
                SubscriberIed = BindSubscriberIed,
                SubscriberLdInst = BindSubscriberLd,
                PublisherIed = BindPublisherIed,
                PublisherLdInst = BindPublisherLd,
                ControlName = BindControlName,
                ServiceType = BindServiceType,
                AppendHistory = AppendHistory
            });
            ReportResult(result.Success, result.Message, result.Warnings, result.OutputPath);
            if (result.Success && result.OutputPath is not null)
                await LoadPathAsync(result.OutputPath);
        });
    }

    /// <summary>为缺失 MAC/APPID 的 GSE/SMV 分配通信地址。</summary>
    [RelayCommand]
    private async Task AllocateAddressesAsync()
    {
        if (!EnsureCap(Caps.CanBind, "地址分配仅适用于 SCD/CID/IID")) return;
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        var output = await _files.PickSaveFileAsync("地址分配输出", Path.GetFileName(SourcePath),
            [new FilePickerFilter { Name = "SCD", Extensions = ["scd"] }]);
        if (output is null) return;

        await RunBusyAsync("分配 MAC/APPID…", async _ =>
        {
            var result = await _binding.AllocateAddressesAsync(new AddressAllocOptions
            {
                SourcePath = SourcePath,
                OutputPath = output,
                OnlyMissing = true,
                AppendHistory = AppendHistory
            });
            ReportResult(result.Success, result.Message, result.Warnings, result.OutputPath);
            if (result.Success && result.OutputPath is not null)
                await LoadPathAsync(result.OutputPath);
        });
    }

    /// <summary>新建空白 SSD 文件并打开。</summary>
    [RelayCommand]
    private async Task CreateSsdAsync()
    {
        var path = await _files.PickSaveFileAsync("新建 SSD", "station.ssd",
            [new FilePickerFilter { Name = "SSD", Extensions = ["ssd"] }]);
        if (path is null) return;
        var result = _ssd.CreateEmpty(path, "S1", "created by SclTrim");
        ReportResult(result.Success, result.Message, [], result.OutputPath);
        if (result.Success && result.OutputPath is not null)
            await LoadPathAsync(result.OutputPath);
    }

    /// <summary>在当前 SSD/SCD 上添加电压等级与间隔。</summary>
    [RelayCommand]
    private async Task AddSsdStructureAsync()
    {
        if (!EnsureCap(Caps.CanSsdEdit, "添加 VL/Bay 仅适用于 SSD/SCD")) return;
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        var output = await _files.PickSaveFileAsync("SSD 输出", Path.GetFileName(SourcePath),
            [new FilePickerFilter { Name = "SSD/SCD", Extensions = ["ssd", "scd"] }]);
        if (output is null) return;

        var vl = _ssd.AddVoltageLevel(new SsdAddVoltageLevelOptions
        {
            SourcePath = SourcePath,
            OutputPath = output,
            Name = SsdVlName
        });
        if (!vl.Success && vl.Message?.Contains("已存在") != true)
        {
            ReportResult(false, vl.Message, [], null);
            return;
        }

        var bay = _ssd.AddBay(new SsdAddBayOptions
        {
            SourcePath = output,
            OutputPath = output,
            VoltageLevelName = SsdVlName,
            BayName = SsdBayName
        });
        ReportResult(bay.Success, bay.Message ?? vl.Message, [], bay.OutputPath);
        if (bay.Success || File.Exists(output))
            await LoadPathAsync(output);
    }

    /// <summary>从 SSD/SCD 解析变电站布局并填充预览框列表。</summary>
    [RelayCommand]
    private void RefreshSsdLayout()
    {
        SsdBoxes.Clear();
        SsdLayoutSummary = "";
        if (!Caps.CanSsdEdit || string.IsNullOrWhiteSpace(SourcePath)) return;
        try
        {
            var layout = _ssd.BuildLayout(SourcePath);
            SsdLayoutSummary = $"Substation {layout.SubstationName} / VL {layout.VoltageLevels.Count}";
            foreach (var vl in layout.VoltageLevels)
            {
                SsdBoxes.Add(new SsdBoxViewModel
                {
                    Label = $"VL:{vl.Name}",
                    X = vl.X,
                    Y = vl.Y,
                    Width = vl.Width,
                    Height = vl.Height,
                    Kind = "VL"
                });
                foreach (var bay in vl.Bays)
                {
                    SsdBoxes.Add(new SsdBoxViewModel
                    {
                        Label = $"Bay:{bay.Name}",
                        X = vl.X + bay.X,
                        Y = vl.Y + bay.Y,
                        Width = bay.Width,
                        Height = bay.Height,
                        Kind = "Bay"
                    });
                }
            }
        }
        catch (Exception ex)
        {
            AppendLog("SSD 布局: " + ex.Message);
        }
    }

    /// <summary>从 SCD 导出选中 IED 的 SED 交换文件。</summary>
    [RelayCommand]
    private async Task ExportSedAsync()
    {
        if (!EnsureCap(Caps.CanSedExport, "导出 SED 仅适用于 SCD/SED")) return;
        if (string.IsNullOrWhiteSpace(SourcePath)) return;
        var selected = Ieds.Where(i => i.IsSelected).Select(i => i.Name).ToList();
        if (selected.Count == 0) { StatusText = "请先在「装置工程→裁剪」勾选要交换的 IED"; return; }
        var path = await _files.PickSaveFileAsync("导出 SED", "exchange.sed",
            [new FilePickerFilter { Name = "SED", Extensions = ["sed"] }]);
        if (path is null) return;

        var result = _sed.ExportSed(new SedExportOptions
        {
            SourceScdPath = SourcePath,
            OutputSedPath = path,
            IedNames = selected,
            AppendHistory = AppendHistory
        });
        ReportResult(result.Success, result.Message, result.Warnings, result.OutputPath);
        if (result.Success) SedPath = result.OutputPath ?? path;
    }

    /// <summary>将 SED 合并导入目标 SCD。</summary>
    [RelayCommand]
    private async Task ImportSedAsync()
    {
        if (!EnsureCap(Caps.CanSedImport, "导入 SED 仅适用于 SCD/SED")) return;
        var sed = string.IsNullOrWhiteSpace(SedPath)
            ? await _files.PickOpenFileAsync("选择 SED",
                [new FilePickerFilter { Name = "SED", Extensions = ["sed", "scd", "xml"] }])
            : SedPath;
        if (sed is null) return;
        if (string.IsNullOrWhiteSpace(SourcePath)) { StatusText = "请先打开目标 SCD"; return; }

        var output = await _files.PickSaveFileAsync("导入 SED 输出", Path.GetFileName(SourcePath),
            [new FilePickerFilter { Name = "SCD", Extensions = ["scd"] }]);
        if (output is null) return;

        var result = _sed.ImportSed(new SedImportOptions
        {
            TargetScdPath = SourcePath,
            SourceSedPath = sed,
            OutputPath = output,
            AppendHistory = AppendHistory
        });
        ReportResult(result.Success, result.Message, result.Warnings, result.OutputPath);
        if (result.Success && result.OutputPath is not null)
            await LoadPathAsync(result.OutputPath);
    }
}

/// <summary>可被订阅的发布控制块在列表中的一行。</summary>
public sealed class PublishableItemViewModel
{
    /// <summary>由发布控制块摘要构造显示行。</summary>
    /// <param name="p">可绑定控制块信息。</param>
    public PublishableItemViewModel(PublishableControlInfo p)
    {
        IedName = p.IedName;
        LdInst = p.LdInst;
        ControlKind = p.ControlKind;
        ControlName = p.ControlName;
        DatSet = p.DatSet ?? "";
        FcdaCount = p.FcdaCount;
        HasAddress = p.HasCommunicationAddress ? "Y" : "N";
        Display = $"{p.IedName}/{p.LdInst}/{p.ControlName} ({p.ControlKind})";
    }

    /// <summary>发布方 IED。</summary>
    public string IedName { get; }
    /// <summary>逻辑设备实例。</summary>
    public string LdInst { get; }
    /// <summary>控制块种类。</summary>
    public string ControlKind { get; }
    /// <summary>控制块名。</summary>
    public string ControlName { get; }
    /// <summary>数据集引用。</summary>
    public string DatSet { get; }
    /// <summary>FCDA 数量。</summary>
    public int FcdaCount { get; }
    /// <summary>是否已有通信地址（Y/N）。</summary>
    public string HasAddress { get; }
    /// <summary>下拉/列表显示文本。</summary>
    public string Display { get; }
}

/// <summary>SSD 布局预览中的一个矩形框（电压等级或间隔）。</summary>
public sealed class SsdBoxViewModel
{
    /// <summary>框旁标签。</summary>
    public required string Label { get; init; }
    /// <summary>VL 或 Bay。</summary>
    public required string Kind { get; init; }
    /// <summary>画布 X。</summary>
    public double X { get; init; }
    /// <summary>画布 Y。</summary>
    public double Y { get; init; }
    /// <summary>宽度。</summary>
    public double Width { get; init; }
    /// <summary>高度。</summary>
    public double Height { get; init; }
}