using Avalonia.Controls;
using Avalonia.Platform.Storage;
using SclTrim.Abstractions.Services;

namespace SclTrim.Desktop.Services;

/// <summary>用 Avalonia StorageProvider 实现文件选择，隔离在 Desktop 宿主。</summary>
public sealed class AvaloniaFilePickerService : IFilePickerService
{
    /// <summary>解析当前主窗口等 TopLevel 的委托。</summary>
    private Func<TopLevel?> _windowProvider;

    /// <summary>创建文件选择服务；窗口可能尚未创建，可稍后 <see cref="SetWindowProvider"/>。</summary>
    /// <param name="windowProvider">返回用于对话框的 TopLevel。</param>
    public AvaloniaFilePickerService(Func<TopLevel?> windowProvider)
    {
        _windowProvider = windowProvider;
    }

    /// <summary>主窗口就绪后更新 TopLevel 提供方。</summary>
    /// <param name="windowProvider">新的窗口解析委托。</param>
    public void SetWindowProvider(Func<TopLevel?> windowProvider) =>
        _windowProvider = windowProvider;

    /// <summary>打开单文件选择对话框。</summary>
    /// <param name="title">对话框标题。</param>
    /// <param name="filters">扩展名过滤器。</param>
    /// <returns>本地路径，取消则为 null。</returns>
    public async Task<string?> PickOpenFileAsync(string title, IReadOnlyList<FilePickerFilter> filters)
    {
        var top = _windowProvider();
        if (top is null)
            return null;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = ToAvaloniaFilters(filters)
        });

        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    /// <summary>打开另存为对话框。</summary>
    /// <param name="title">对话框标题。</param>
    /// <param name="suggestedFileName">建议文件名。</param>
    /// <param name="filters">文件类型选项。</param>
    /// <returns>保存路径，取消则为 null。</returns>
    public async Task<string?> PickSaveFileAsync(
        string title,
        string suggestedFileName,
        IReadOnlyList<FilePickerFilter> filters)
    {
        var top = _windowProvider();
        if (top is null)
            return null;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedFileName,
            FileTypeChoices = ToAvaloniaFilters(filters)
        });

        return file?.TryGetLocalPath();
    }

    /// <summary>将抽象过滤器映射为 Avalonia FilePickerFileType 列表。</summary>
    /// <param name="filters">SCL 侧过滤器定义。</param>
    private static List<Avalonia.Platform.Storage.FilePickerFileType> ToAvaloniaFilters(
        IReadOnlyList<FilePickerFilter> filters)
    {
        var list = new List<Avalonia.Platform.Storage.FilePickerFileType>();
        foreach (var f in filters)
        {
            if (f.Extensions.Count == 1 && f.Extensions[0] == "*")
            {
                list.Add(Avalonia.Platform.Storage.FilePickerFileTypes.All);
                continue;
            }

            list.Add(new Avalonia.Platform.Storage.FilePickerFileType(f.Name)
            {
                Patterns = f.Extensions.Select(e => e.StartsWith('.') ? $"*{e}" : $"*.{e}").ToArray()
            });
        }

        return list;
    }
}