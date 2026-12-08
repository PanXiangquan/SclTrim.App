using CommunityToolkit.Mvvm.ComponentModel;
using SclTrim.Abstractions.Models;

namespace SclTrim.Ui.ViewModels;

/// <summary>单个 IED 在列表中的展示与勾选状态。</summary>
public partial class IedItemViewModel : ViewModelBase
{
    /// <summary>从领域模型构造可绑定的 IED 行。</summary>
    /// <param name="info">解析得到的 IED 摘要。</param>
    public IedItemViewModel(IedInfo info)
    {
        Name = info.Name;
        Desc = info.Desc ?? "";
        Manufacturer = info.Manufacturer ?? "";
        Type = info.Type ?? "";
        ConfigVersion = info.ConfigVersion ?? "";
        AccessPointCount = info.AccessPointCount;
        LogicalDeviceCount = info.LogicalDeviceCount;
        IsSelected = info.IsSelected;
    }

    /// <summary>IED 名称（name 属性）。</summary>
    public string Name { get; }
    /// <summary>描述（desc）。</summary>
    public string Desc { get; }
    /// <summary>制造厂家。</summary>
    public string Manufacturer { get; }
    /// <summary>装置型号 type。</summary>
    public string Type { get; }
    /// <summary>配置版本 configVersion。</summary>
    public string ConfigVersion { get; }
    /// <summary>访问点数量。</summary>
    public int AccessPointCount { get; }
    /// <summary>逻辑设备数量。</summary>
    public int LogicalDeviceCount { get; }

    /// <summary>是否参与裁剪/删除等批量操作。</summary>
    [ObservableProperty]
    private bool _isSelected;
}