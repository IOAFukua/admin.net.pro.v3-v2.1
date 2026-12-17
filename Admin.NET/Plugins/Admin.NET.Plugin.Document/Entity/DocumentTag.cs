// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档标签表
/// </summary>
[SugarTable(null, "文档标签表")]
[IncreTable]
public partial class DocumentTag : EntityTenant
{
    /// <summary>
    /// 标签名称
    /// </summary>
    [SugarColumn(ColumnDescription = "标签名称", Length = 64)]
    [Required, MaxLength(64)]
    public virtual string Name { get; set; } = string.Empty;

    /// <summary>
    /// 标签颜色
    /// </summary>
    [SugarColumn(ColumnDescription = "标签颜色", Length = 16)]
    [MaxLength(16)]
    public virtual string? Color { get; set; }

    /// <summary>
    /// 使用次数
    /// </summary>
    [SugarColumn(ColumnDescription = "使用次数", DefaultValue = "0")]
    public virtual int UseCount { get; set; } = 0;
}