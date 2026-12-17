// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档操作日志表
/// </summary>
[SugarTable(null, "文档操作日志表")]
[IncreTable]
public partial class DocumentLog : EntityTenantId
{
    /// <summary>
    /// 文档ID
    /// </summary>
    [SugarColumn(ColumnDescription = "文档ID")]
    [Required]
    public virtual long DocumentId { get; set; }

    /// <summary>
    /// 操作类型
    /// </summary>
    [SugarColumn(ColumnDescription = "操作类型")]
    [Required]
    public virtual DocumentOperationTypeEnum OperationType { get; set; }

    /// <summary>
    /// 操作人ID
    /// </summary>
    [SugarColumn(ColumnDescription = "操作人ID")]
    public virtual long? OperatorId { get; set; }

    /// <summary>
    /// 操作人姓名
    /// </summary>
    [SugarColumn(ColumnDescription = "操作人姓名", Length = 64)]
    [MaxLength(64)]
    public virtual string? OperatorName { get; set; }

    /// <summary>
    /// IP地址
    /// </summary>
    [SugarColumn(ColumnDescription = "IP地址", Length = 64)]
    [MaxLength(64)]
    public virtual string? IpAddress { get; set; }

    /// <summary>
    /// 操作描述
    /// </summary>
    [SugarColumn(ColumnDescription = "操作描述", Length = 500)]
    [MaxLength(500)]
    public virtual string? Description { get; set; }
}