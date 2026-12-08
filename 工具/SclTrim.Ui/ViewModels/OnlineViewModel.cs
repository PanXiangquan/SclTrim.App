using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Iec61850.Online.Abstractions;

namespace SclTrim.Ui.ViewModels;

/// <summary>在线 MMS：只依赖 Online.Abstractions，真机实现由 Desktop 注入。</summary>
public partial class OnlineViewModel : ViewModelBase
{
    /// <summary>注入的 MMS 客户端（真机或桩）。</summary>
    private readonly IMmsClient _mms;

    /// <summary>创建在线调试 ViewModel。</summary>
    /// <param name="mms">MMS 客户端实现。</param>
    public OnlineViewModel(IMmsClient mms)
    {
        _mms = mms;
    }

    /// <summary>关联成功后读到的逻辑设备名列表。</summary>
    public ObservableCollection<string> LogicalDevices { get; } = [];

    /// <summary>IED IP 或主机名。</summary>
    [ObservableProperty] private string _host = "192.168.1.10";
    /// <summary>MMS 端口。</summary>
    [ObservableProperty] private int _port = 102;
    /// <summary>待读取的对象引用。</summary>
    [ObservableProperty] private string _objectReference = "PROT/LLN0.Mod.stVal";
    /// <summary>最近一次读到的值文本。</summary>
    [ObservableProperty] private string _readValue = "";
    /// <summary>连接/操作状态条消息。</summary>
    [ObservableProperty] private string _status = "未连接";
    /// <summary>长操作进行中时为 true，禁用重复点击。</summary>
    [ObservableProperty] private bool _isBusy;
    /// <summary>是否已与 IED 关联。</summary>
    [ObservableProperty] private bool _isConnected;

    /// <summary>按当前 Host/Port 建立 MMS 关联并在成功后刷新 LD 列表。</summary>
    [RelayCommand]
    private async Task ConnectAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        Status = $"连接 {Host}:{Port}…";
        try
        {
            await _mms.ConnectAsync(new MmsEndpoint { Host = Host.Trim(), Port = Port });
            IsConnected = _mms.IsConnected;
            Status = IsConnected ? $"已连接 {Host}:{Port}" : "连接失败";
            if (IsConnected)
                await RefreshDirectoryAsync();
        }
        catch (Exception ex)
        {
            IsConnected = false;
            Status = "连接失败: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>断开 MMS 并清空目录列表。</summary>
    [RelayCommand]
    private async Task DisconnectAsync()
    {
        try
        {
            await _mms.DisconnectAsync();
        }
        catch
        {
            // 断开时偶发异常可忽略
        }

        IsConnected = false;
        LogicalDevices.Clear();
        Status = "已断开";
    }

    /// <summary>重新读取服务器 LD 目录。</summary>
    [RelayCommand]
    private async Task RefreshDirectoryAsync()
    {
        if (!_mms.IsConnected) return;
        IsBusy = true;
        try
        {
            var list = await _mms.GetLogicalDeviceListAsync();
            LogicalDevices.Clear();
            foreach (var ld in list)
                LogicalDevices.Add(ld);
            Status = $"目录 {LogicalDevices.Count} 个 LD";
        }
        catch (Exception ex)
        {
            Status = "读目录失败: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>读取 <see cref="ObjectReference"/> 当前值。</summary>
    [RelayCommand]
    private async Task ReadAsync()
    {
        if (!_mms.IsConnected) return;
        IsBusy = true;
        try
        {
            var value = await _mms.ReadAsync(ObjectReference.Trim());
            ReadValue = value?.Value ?? "(null)";
            Status = value is null ? "读取无结果" : $"已读 {ObjectReference}";
        }
        catch (Exception ex)
        {
            ReadValue = "";
            Status = "读取失败: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}