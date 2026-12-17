// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档输出
/// </summary>
public class DocumentOutput
{
    /// <summary>
    /// 文档ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 文档编号
    /// </summary>
    public string DocumentNo { get; set; } = string.Empty;

    /// <summary>
    /// 文档名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 文件ID
    /// </summary>
    public long FileId { get; set; }

    /// <summary>
    /// 文件URL
    /// </summary>
    public string? FileUrl { get; set; }

    /// <summary>
    /// 文档类型
    /// </summary>
    public DocumentTypeEnum DocumentType { get; set; }

    /// <summary>
    /// 文件大小（KB）
    /// </summary>
    public long SizeKb { get; set; }

    /// <summary>
    /// 文件大小信息
    /// </summary>
    public string? SizeInfo { get; set; }

    /// <summary>
    /// 缩略图URL
    /// </summary>
    public string? Thumbnail { get; set; }

    /// <summary>
    /// 分类ID
    /// </summary>
    public long? CategoryId { get; set; }

    /// <summary>
    /// 分类名称
    /// </summary>
    public string? CategoryName { get; set; }

    /// <summary>
    /// 分类颜色
    /// </summary>
    public string? CategoryColor { get; set; }

    /// <summary>
    /// 描述
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 版本号
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public DocumentStatusEnum Status { get; set; }

    /// <summary>
    /// 最后访问时间
    /// </summary>
    public DateTime? LastAccessTime { get; set; }

    /// <summary>
    /// 访问次数
    /// </summary>
    public int AccessCount { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// 创建人
    /// </summary>
    public string? CreateUserName { get; set; }

    /// <summary>
    /// 标签列表
    /// </summary>
    public List<DocumentTagOutput> Tags { get; set; } = new();
}