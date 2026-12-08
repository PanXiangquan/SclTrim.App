using SclTrim.Abstractions.Models;

namespace SclTrim.Ui.ViewModels;

/// <summary>虚端子（ExtRef）连接关系的一行展示。</summary>
public sealed class ExtRefItemViewModel
{
    /// <summary>从 ExtRef 元数据生成订阅方/发布方路径摘要。</summary>
    /// <param name="e">ExtRef 信息。</param>
    public ExtRefItemViewModel(ExtRefInfo e)
    {
        ConsumerIed = e.ConsumerIed;
        ConsumerPath = $"{e.ConsumerLdInst}/{e.ConsumerLn}";
        ProviderIed = e.ProviderIed;
        ProviderPath = $"{e.ProviderLdInst}/{e.ProviderLnClass}{e.ProviderLnInst}.{e.DoName}.{e.DaName}".Trim('.');
        SrcCbName = e.SrcCbName ?? "";
        ServiceType = e.ServiceType ?? "";
        Desc = e.Desc ?? "";
    }

    /// <summary>消费方 IED 名称。</summary>
    public string ConsumerIed { get; }
    /// <summary>消费方 LD/LN 路径。</summary>
    public string ConsumerPath { get; }
    /// <summary>提供方 IED 名称。</summary>
    public string ProviderIed { get; }
    /// <summary>提供方 DO/DA 路径。</summary>
    public string ProviderPath { get; }
    /// <summary>源控制块名称。</summary>
    public string SrcCbName { get; }
    /// <summary>服务类型（GOOSE/SV 等）。</summary>
    public string ServiceType { get; }
    /// <summary>描述。</summary>
    public string Desc { get; }
}