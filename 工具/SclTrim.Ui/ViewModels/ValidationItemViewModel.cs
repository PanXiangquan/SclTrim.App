using SclTrim.Abstractions.Models;

namespace SclTrim.Ui.ViewModels;

/// <summary>单条校验/审查结果在界面上的行模型。</summary>
public sealed class ValidationItemViewModel
{
    /// <summary>将校验发现映射为可绑定属性。</summary>
    /// <param name="f">校验输出项。</param>
    public ValidationItemViewModel(ValidationFinding f)
    {
        Severity = f.Severity.ToString();
        Code = f.Code;
        Message = f.Message;
        Location = f.Location ?? "";
    }

    /// <summary>严重级别（Error / Warning 等）。</summary>
    public string Severity { get; }
    /// <summary>规则或错误代码。</summary>
    public string Code { get; }
    /// <summary>人类可读消息。</summary>
    public string Message { get; }
    /// <summary>XML 或逻辑位置。</summary>
    public string Location { get; }
}