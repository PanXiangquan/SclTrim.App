using SclTrim.Abstractions.Models;

namespace SclTrim.Ui.ViewModels;

/// <summary>文件比对结果的一条差异行。</summary>
public sealed class DiffItemViewModel
{
    /// <summary>由差异条目构造界面行。</summary>
    /// <param name="e">差异记录。</param>
    public DiffItemViewModel(DiffEntry e)
    {
        Kind = e.Kind.ToString();
        Category = e.Category;
        Path = e.Path;
        Before = e.Before ?? "";
        After = e.After ?? "";
        Message = e.Message ?? "";
    }

    /// <summary>变更种类（新增/删除/修改）。</summary>
    public string Kind { get; }
    /// <summary>差异分类。</summary>
    public string Category { get; }
    /// <summary>逻辑路径。</summary>
    public string Path { get; }
    /// <summary>左侧（变更前）值。</summary>
    public string Before { get; }
    /// <summary>右侧（变更后）值。</summary>
    public string After { get; }
    /// <summary>说明消息。</summary>
    public string Message { get; }
}

/// <summary>通信子网地址表的一行（GOOSE/SV/MMS 等）。</summary>
public sealed class CommItemViewModel
{
    /// <summary>由通信地址信息构造表格行。</summary>
    /// <param name="c">通信地址条目。</param>
    public CommItemViewModel(CommAddressInfo c)
    {
        SubNetwork = c.SubNetwork;
        IedName = c.IedName;
        ApName = c.ApName;
        Kind = c.Kind ?? "";
        LdInst = c.LdInst ?? "";
        CbName = c.CbName ?? "";
        Ip = c.Ip ?? "";
        Mac = c.Mac ?? "";
        AppId = c.AppId ?? "";
    }

    /// <summary>子网名称。</summary>
    public string SubNetwork { get; }
    /// <summary>IED 名称。</summary>
    public string IedName { get; }
    /// <summary>访问点名称。</summary>
    public string ApName { get; }
    /// <summary>通信类型标识。</summary>
    public string Kind { get; }
    /// <summary>逻辑设备实例。</summary>
    public string LdInst { get; }
    /// <summary>控制块名称。</summary>
    public string CbName { get; }
    /// <summary>IP 地址。</summary>
    public string Ip { get; }
    /// <summary>MAC 地址。</summary>
    public string Mac { get; }
    /// <summary>APPID 或相关标识。</summary>
    public string AppId { get; }
}

/// <summary>GOOSE/SV 等控制块清单的一行。</summary>
public sealed class ControlBlockItemViewModel
{
    /// <summary>由控制块摘要构造列表行。</summary>
    /// <param name="c">控制块信息。</param>
    public ControlBlockItemViewModel(ControlBlockInfo c)
    {
        IedName = c.IedName;
        LdInst = c.LdInst;
        Kind = c.Kind;
        Name = c.Name;
        DatSet = c.DatSet ?? "";
        ConfRev = c.ConfRev ?? "";
        AppIdOrSmvId = c.AppIdOrSmvId ?? "";
        FcdaCount = c.FcdaCount?.ToString() ?? "";
    }

    /// <summary>所属 IED。</summary>
    public string IedName { get; }
    /// <summary>逻辑设备实例。</summary>
    public string LdInst { get; }
    /// <summary>控制块类型（GSE/SMV 等）。</summary>
    public string Kind { get; }
    /// <summary>控制块名。</summary>
    public string Name { get; }
    /// <summary>数据集引用。</summary>
    public string DatSet { get; }
    /// <summary>配置版本 confRev。</summary>
    public string ConfRev { get; }
    /// <summary>APPID 或 SMV ID。</summary>
    public string AppIdOrSmvId { get; }
    /// <summary>FCDA 成员数量（字符串化）。</summary>
    public string FcdaCount { get; }
}

/// <summary>SCL Header 历史（Hitem）记录的一行。</summary>
public sealed class HistoryItemViewModel
{
    /// <summary>由历史条目构造展示模型。</summary>
    /// <param name="h">Header 历史项。</param>
    public HistoryItemViewModel(HistoryItemInfo h)
    {
        Version = h.Version ?? "";
        Revision = h.Revision ?? "";
        When = h.When ?? "";
        Who = h.Who ?? "";
        What = h.What ?? "";
        Why = h.Why ?? "";
    }

    /// <summary>版本号 version。</summary>
    public string Version { get; }
    /// <summary>修订号 revision。</summary>
    public string Revision { get; }
    /// <summary>时间 when。</summary>
    public string When { get; }
    /// <summary>操作者 who。</summary>
    public string Who { get; }
    /// <summary>变更内容 what。</summary>
    public string What { get; }
    /// <summary>变更原因 why。</summary>
    public string Why { get; }
}