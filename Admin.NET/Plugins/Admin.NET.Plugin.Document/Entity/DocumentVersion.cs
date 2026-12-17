// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档版本表
/// </summary>
[SugarTable(null, "文档版本表")]
[IncreTable]
public partial class DocumentVersion : EntityTenantId
{
    /// <summary>
    /// 文档ID
    /// </summary>
    [SugarColumn(ColumnDescription = "文档ID")]
    [Required]
    public virtual long DocumentId { get; set; }

    /// <summary>
    /// 版本号
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号", Length = 32)]
    [Required, MaxLength(32)]
    public virtual string Version { get; set; } = string.Empty;

    /// <summary>
    /// 文件ID（关联SysFile）
    /// </summary>
    [SugarColumn(ColumnDescription = "文件ID")]
    [Required]
    public virtual long FileId { get; set; }

    /// <summary>
    /// 变更说明
    /// </summary>
    [SugarColumn(ColumnDescription = "变更说明", Length = 500)]
    [MaxLength(500)]
    public virtual string? ChangeDescription { get; set; }
}