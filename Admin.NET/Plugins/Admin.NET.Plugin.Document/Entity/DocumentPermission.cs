// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档权限表
/// </summary>
[SugarTable(null, "文档权限表")]
[IncreTable]
public partial class DocumentPermission : EntityTenantId
{
    /// <summary>
    /// 文档ID
    /// </summary>
    [SugarColumn(ColumnDescription = "文档ID")]
    [Required]
    public virtual long DocumentId { get; set; }

    /// <summary>
    /// 权限类型
    /// </summary>
    [SugarColumn(ColumnDescription = "权限类型")]
    [Required]
    public virtual DocumentPermissionTypeEnum PermissionType { get; set; }

    /// <summary>
    /// 授权对象类型（1-用户，2-部门，3-角色）
    /// </summary>
    [SugarColumn(ColumnDescription = "授权对象类型")]
    [Required]
    public virtual int ObjectType { get; set; }

    /// <summary>
    /// 授权对象ID（用户ID、部门ID或角色ID）
    /// </summary>
    [SugarColumn(ColumnDescription = "授权对象ID")]
    [Required]
    public virtual long ObjectId { get; set; }
}