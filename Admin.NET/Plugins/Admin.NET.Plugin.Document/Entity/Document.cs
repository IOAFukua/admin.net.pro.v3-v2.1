// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档主表
/// </summary>
[SugarTable(null, "文档主表")]
[IncreTable]
public partial class Document : EntityTenantBaseData
{
    /// <summary>
    /// 文档编号
    /// </summary>
    [SugarColumn(ColumnDescription = "文档编号", Length = 64)]
    [MaxLength(64)]
    public virtual string DocumentNo { get; set; } = string.Empty;

    /// <summary>
    /// 文档名称
    /// </summary>
    [SugarColumn(ColumnDescription = "文档名称", Length = 255)]
    [Required, MaxLength(255)]
    public virtual string Name { get; set; } = string.Empty;

    /// <summary>
    /// 文件ID（关联SysFile）
    /// </summary>
    [SugarColumn(ColumnDescription = "文件ID")]
    [Required]
    public virtual long FileId { get; set; }

    /// <summary>
    /// 文档类型
    /// </summary>
    [SugarColumn(ColumnDescription = "文档类型")]
    public virtual DocumentTypeEnum DocumentType { get; set; }

    /// <summary>
    /// 文件大小（KB）
    /// </summary>
    [SugarColumn(ColumnDescription = "文件大小KB")]
    public virtual long SizeKb { get; set; }

    /// <summary>
    /// 缩略图URL
    /// </summary>
    [SugarColumn(ColumnDescription = "缩略图URL", Length = 512)]
    [MaxLength(512)]
    public virtual string? Thumbnail { get; set; }

    /// <summary>
    /// 分类ID
    /// </summary>
    [SugarColumn(ColumnDescription = "分类ID")]
    public virtual long? CategoryId { get; set; }

    /// <summary>
    /// 描述
    /// </summary>
    [SugarColumn(ColumnDescription = "描述", Length = 500)]
    [MaxLength(500)]
    public virtual string? Description { get; set; }

    /// <summary>
    /// 版本号
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号", Length = 32)]
    [MaxLength(32)]
    public virtual string? Version { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    [SugarColumn(ColumnDescription = "状态", DefaultValue = "1")]
    public virtual DocumentStatusEnum Status { get; set; } = DocumentStatusEnum.Draft;

    /// <summary>
    /// 最后访问时间
    /// </summary>
    [SugarColumn(ColumnDescription = "最后访问时间")]
    public virtual DateTime? LastAccessTime { get; set; }

    /// <summary>
    /// 访问次数
    /// </summary>
    [SugarColumn(ColumnDescription = "访问次数", DefaultValue = "0")]
    public virtual int AccessCount { get; set; } = 0;

    /// <summary>
    /// 排序码
    /// </summary>
    [SugarColumn(ColumnDescription = "排序码", DefaultValue = "0")]
    public virtual int Sort { get; set; } = 0;
}