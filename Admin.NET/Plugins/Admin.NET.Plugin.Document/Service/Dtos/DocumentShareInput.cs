// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档分享设置输入
/// </summary>
public class DocumentShareInput
{
    /// <summary>
    /// 文档ID
    /// </summary>
    [Required(ErrorMessage = "文档ID不能为空")]
    public long DocumentId { get; set; }

    /// <summary>
    /// 分享密码
    /// </summary>
    [MaxLength(64, ErrorMessage = "分享密码长度不能超过64")]
    public string? Password { get; set; }

    /// <summary>
    /// 有效期（天，0表示永久）
    /// </summary>
    public int ValidDays { get; set; } = 0;

    /// <summary>
    /// 分享权限（1-查看，2-下载）
    /// </summary>
    public int SharePermission { get; set; } = 1;
}