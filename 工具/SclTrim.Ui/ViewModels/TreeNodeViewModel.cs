using SclTrim.Abstractions.Models;
using System.Collections.ObjectModel;

namespace SclTrim.Ui.ViewModels;

/// <summary>SCL 浏览树的节点，对应一条逻辑对象及其子节点。</summary>
public sealed class TreeNodeViewModel : ViewModelBase
{
    /// <summary>由 <see cref="SclTreeNode"/> 递归构造树。</summary>
    /// <param name="node">服务层树节点。</param>
    public TreeNodeViewModel(SclTreeNode node)
    {
        Kind = node.Kind;
        Name = node.Name;
        Detail = node.Detail ?? "";
        Display = string.IsNullOrWhiteSpace(Detail) ? $"[{Kind}] {Name}" : $"[{Kind}] {Name} — {Detail}";
        foreach (var child in node.Children)
            Children.Add(new TreeNodeViewModel(child));
    }

    /// <summary>节点类型（IED、LD、LN 等）。</summary>
    public string Kind { get; }
    /// <summary>节点名称。</summary>
    public string Name { get; }
    /// <summary>附加说明（可为空）。</summary>
    public string Detail { get; }
    /// <summary>列表/树控件显示用格式化文本。</summary>
    public string Display { get; }
    /// <summary>子节点集合。</summary>
    public ObservableCollection<TreeNodeViewModel> Children { get; } = [];
}