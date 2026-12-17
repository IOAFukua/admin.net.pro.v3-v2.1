// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档统计输出
/// </summary>
public class DocumentStatisticsOutput
{
    /// <summary>
    /// 文档总数
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// 总大小（KB）
    /// </summary>
    public long TotalSizeKb { get; set; }

    /// <summary>
    /// 总大小信息
    /// </summary>
    public string TotalSizeInfo { get; set; } = string.Empty;

    /// <summary>
    /// 今日上传数
    /// </summary>
    public int TodayUploadCount { get; set; }

    /// <summary>
    /// 今日下载数
    /// </summary>
    public int TodayDownloadCount { get; set; }

    /// <summary>
    /// 今日访问数
    /// </summary>
    public int TodayAccessCount { get; set; }

    /// <summary>
    /// 分享数量
    /// </summary>
    public int TotalShareCount { get; set; }

    /// <summary>
    /// 回收站文档数量
    /// </summary>
    public int RecycleCount { get; set; }

    /// <summary>
    /// 按类型统计
    /// </summary>
    public List<DocumentTypeStatistics> TypeStatistics { get; set; } = new();

    /// <summary>
    /// 按分类统计
    /// </summary>
    public List<DocumentCategoryStatistics> CategoryStatistics { get; set; } = new();
}

/// <summary>
/// 文档类型统计
/// </summary>
public class DocumentTypeStatistics
{
    /// <summary>
    /// 文档类型
    /// </summary>
    public DocumentTypeEnum DocumentType { get; set; }

    /// <summary>
    /// 数量
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// 大小（KB）
    /// </summary>
    public long SizeKb { get; set; }
}

/// <summary>
/// 文档分类统计
/// </summary>
public class DocumentCategoryStatistics
{
    /// <summary>
    /// 分类ID
    /// </summary>
    public long CategoryId { get; set; }

    /// <summary>
    /// 分类名称
    /// </summary>
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>
    /// 数量
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// 大小（KB）
    /// </summary>
    public long SizeKb { get; set; }
}

/// <summary>
/// 文档标签输出
/// </summary>
public class DocumentTagOutput
{
    /// <summary>
    /// 标签ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 标签名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 标签颜色
    /// </summary>
    public string? Color { get; set; }
}

/// <summary>
/// 文档版本输出
/// </summary>
public class DocumentVersionOutput
{
    /// <summary>
    /// 版本ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 版本号
    /// </summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// 文件ID
    /// </summary>
    public long FileId { get; set; }

    /// <summary>
    /// 文件URL
    /// </summary>
    public string? FileUrl { get; set; }

    /// <summary>
    /// 变更说明
    /// </summary>
    public string? ChangeDescription { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// 创建人
    /// </summary>
    public string? CreateUserName { get; set; }
}