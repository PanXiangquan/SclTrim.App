using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SclTrim.Abstractions.Services;
using System.Collections.ObjectModel;

namespace SclTrim.Ui.ViewModels;

/// <summary>
/// OpenSCD 风格 GOOSE/SV 订阅矩阵：左列发布控制块/FCDA，右列订阅 LN 与已有 ExtRef。
/// </summary>
public partial class BindingMatrixViewModel : ViewModelBase
{
    private readonly ISclSubscriptionService _sub;
    private readonly Func<string?> _sourcePath;
    private readonly Action<string> _log;
    private readonly Func<string, Task> _reload;

    /// <summary>构造订阅矩阵 VM。</summary>
    public BindingMatrixViewModel(
        ISclSubscriptionService sub,
        Func<string?> sourcePath,
        Action<string> log,
        Func<string, Task> reload)
    {
        _sub = sub;
        _sourcePath = sourcePath;
        _log = log;
        _reload = reload;
        Configure("GOOSE", isDataBinding: false);
    }

    /// <summary>GOOSE 或 SV。</summary>
    [ObservableProperty] private string _serviceType = "GOOSE";

    /// <summary>true 为数据绑定（FCDA），false 为报文绑定（控制块）。</summary>
    [ObservableProperty] private bool _isDataBinding;

    /// <summary>later-binding：数据绑定时不写 daName。</summary>
    [ObservableProperty] private bool _laterBinding = true;

    /// <summary>操作结果。</summary>
    [ObservableProperty] private string _resultText = "选择发布控制块与订阅 LN 后点「订阅」。";

    /// <summary>当前选中的发布控制块。</summary>
    [ObservableProperty] private SubscriptionControlInfo? _selectedControl;

    /// <summary>当前选中的 FCDA。</summary>
    [ObservableProperty] private SubscriptionFcdaInfo? _selectedFcda;

    /// <summary>当前选中的订阅 LN。</summary>
    [ObservableProperty] private SubscriptionLnInfo? _selectedLn;

    /// <summary>当前选中的已有 ExtRef。</summary>
    [ObservableProperty] private SubscriptionExtRefInfo? _selectedExtRef;

    /// <summary>发布控制块列表。</summary>
    public ObservableCollection<SubscriptionControlInfo> Controls { get; } = [];

    /// <summary>选中控制块的 FCDA。</summary>
    public ObservableCollection<SubscriptionFcdaInfo> Fcdas { get; } = [];

    /// <summary>订阅侧 LN。</summary>
    public ObservableCollection<SubscriptionLnInfo> SubscriberLns { get; } = [];

    /// <summary>已有 ExtRef。</summary>
    public ObservableCollection<SubscriptionExtRefInfo> ExtRefs { get; } = [];

    /// <summary>面板标题。</summary>
    public string Title => IsDataBinding
        ? $"{ServiceType} 数据绑定（FCDA → ExtRef）"
        : $"{ServiceType} 报文绑定（控制块 → ExtRef）";

    /// <summary>切换插件时设置服务类型与绑定粒度。</summary>
    public void Configure(string serviceType, bool isDataBinding)
    {
        ServiceType = serviceType;
        IsDataBinding = isDataBinding;
        OnPropertyChanged(nameof(Title));
        Reload();
    }

    /// <summary>从当前 SCL 重载左/右列表。</summary>
    [RelayCommand]
    public void Reload()
    {
        Controls.Clear();
        Fcdas.Clear();
        SubscriberLns.Clear();
        ExtRefs.Clear();
        SelectedControl = null;
        SelectedFcda = null;
        SelectedLn = null;
        SelectedExtRef = null;

        var path = _sourcePath();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            ResultText = "请先打开 SCL 文件。";
            return;
        }

        try
        {
            foreach (var c in _sub.ListControls(path, ServiceType))
                Controls.Add(c);
            foreach (var ln in _sub.ListSubscriberLns(path))
                SubscriberLns.Add(ln);
            foreach (var ext in _sub.ListExtRefs(path)
                         .Where(e => string.IsNullOrEmpty(e.ServiceType) ||
                                     e.ServiceType.Equals(ServiceType, StringComparison.OrdinalIgnoreCase)))
                ExtRefs.Add(ext);
            ResultText = $"已列出 {Controls.Count} 个 {ServiceType} 控制块，{ExtRefs.Count} 条 ExtRef。";
        }
        catch (Exception ex)
        {
            ResultText = ex.Message;
        }
    }

    /// <summary>选中控制块后加载 FCDA。</summary>
    partial void OnSelectedControlChanged(SubscriptionControlInfo? value)
    {
        Fcdas.Clear();
        SelectedFcda = null;
        var path = _sourcePath();
        if (value is null || string.IsNullOrWhiteSpace(path)) return;
        try
        {
            foreach (var f in _sub.ListFcdas(path, value.IedName, value.LdInst, value.ControlName))
                Fcdas.Add(f);
        }
        catch (Exception ex)
        {
            ResultText = ex.Message;
        }
    }

    /// <summary>把当前发布侧订阅到选中 LN。</summary>
    [RelayCommand]
    private async Task BindAsync()
    {
        var path = _sourcePath();
        if (string.IsNullOrWhiteSpace(path))
        {
            ResultText = "请先打开 SCL 文件。";
            return;
        }
        if (SelectedControl is null || SelectedLn is null)
        {
            ResultText = "请同时选择左侧控制块与右侧订阅 LN。";
            return;
        }
        if (IsDataBinding && SelectedFcda is null)
        {
            ResultText = "数据绑定请再选择一条 FCDA。";
            return;
        }

        SubscriptionEditResult result;
        if (!IsDataBinding)
        {
            result = _sub.BindControl(new BindControlOptions
            {
                SourcePath = path,
                PublisherIed = SelectedControl.IedName,
                PublisherLdInst = SelectedControl.LdInst,
                ControlName = SelectedControl.ControlName,
                ServiceType = ServiceType,
                SubscriberIed = SelectedLn.IedName,
                SubscriberLdInst = SelectedLn.LdInst,
                SubscriberLnClass = SelectedLn.LnClass,
                SubscriberLnInst = SelectedLn.LnInst
            });
        }
        else
        {
            result = _sub.BindFcda(new BindFcdaOptions
            {
                SourcePath = path,
                PublisherIed = SelectedControl.IedName,
                PublisherLdInst = SelectedControl.LdInst,
                ControlName = SelectedControl.ControlName,
                ServiceType = ServiceType,
                FcdaLdInst = SelectedFcda!.LdInst,
                Prefix = SelectedFcda.Prefix,
                LnClass = SelectedFcda.LnClass,
                LnInst = SelectedFcda.LnInst,
                DoName = SelectedFcda.DoName,
                DaName = SelectedFcda.DaName,
                LaterBinding = LaterBinding,
                SubscriberIed = SelectedLn.IedName,
                SubscriberLdInst = SelectedLn.LdInst,
                SubscriberLnClass = SelectedLn.LnClass,
                SubscriberLnInst = SelectedLn.LnInst
            });
        }

        ResultText = result.Message ?? "";
        _log("订阅: " + ResultText);
        if (result.Success && result.Count > 0)
            await _reload(path);
        else
            Reload();
    }

    /// <summary>按选中 ExtRef 解绑。</summary>
    [RelayCommand]
    private async Task UnbindAsync()
    {
        var path = _sourcePath();
        if (string.IsNullOrWhiteSpace(path) || SelectedExtRef is null)
        {
            ResultText = "请先选择右侧一条 ExtRef。";
            return;
        }

        var result = _sub.Unbind(new UnbindExtRefOptions
        {
            SourcePath = path,
            SubscriberIed = SelectedExtRef.ConsumerIed,
            PublisherIed = SelectedExtRef.PublisherIed,
            ControlName = SelectedExtRef.SrcCbName,
            DoName = string.IsNullOrEmpty(SelectedExtRef.DoName) ? null : SelectedExtRef.DoName
        });
        ResultText = result.Message ?? "";
        _log("取消订阅: " + ResultText);
        if (result.Success)
            await _reload(path);
        else
            Reload();
    }
}
