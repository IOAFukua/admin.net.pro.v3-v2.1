// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流表单表 - 存储 VForm3 设计器设计的表单模板
/// </summary>
[SugarTable("WorkFlowForm", "工作流-表单表")]
[IncreTable]
public class WorkflowForm : EntityTenant
{
    /// <summary>
    /// 表单编码（全局唯一，用于关联）
    /// </summary>
    [SugarColumn(ColumnDescription = "表单编码", Length = 64)]
    [MaxLength(64)]
    public string Code { get; set; }

    /// <summary>
    /// 表单名称
    /// </summary>
    [SugarColumn(ColumnDescription = "表单名称", Length = 64)]
    [MaxLength(64)]
    public string Name { get; set; }

    /// <summary>
    /// 表单分类
    /// </summary>
    [SugarColumn(ColumnDescription = "表单分类", Length = 32, IsNullable = true)]
    [MaxLength(32)]
    public string? Category { get; set; }

    /// <summary>
    /// 表单描述
    /// </summary>
    [SugarColumn(ColumnDescription = "表单描述", Length = 256, IsNullable = true)]
    [MaxLength(256)]
    public string? Description { get; set; }

    /// <summary>
    /// 表单 Schema（VForm3 设计器输出的表单结构 JSON）
    /// </summary>
    [SugarColumn(ColumnDescription = "表单Schema", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? SchemaJson { get; set; }

    /// <summary>
    /// UI Schema（VForm3 设计器输出的 UI 配置 JSON）
    /// </summary>
    [SugarColumn(ColumnDescription = "UI配置", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? UiSchemaJson { get; set; }

    /// <summary>
    /// 校验/联动规则（VForm3 设计器输出的规则配置 JSON）
    /// </summary>
    [SugarColumn(ColumnDescription = "规则配置", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? RuleJson { get; set; }

    /// <summary>
    /// 表单版本号（每次发布自动递增）
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号")]
    public int Version { get; set; } = 1;

    /// <summary>
    /// 是否已发布（已发布的表单才能被流程使用）
    /// </summary>
    [SugarColumn(ColumnDescription = "是否发布")]
    public bool IsPublished { get; set; } = false;

    /// <summary>
    /// 发布时间
    /// </summary>
    [SugarColumn(ColumnDescription = "发布时间", IsNullable = true)]
    public DateTime? PublishedTime { get; set; }

    /// <summary>
    /// 状态（0-禁用，1-启用）
    /// </summary>
    [SugarColumn(ColumnDescription = "状态")]
    public int Status { get; set; } = 1;

    /// <summary>
    /// 图标
    /// </summary>
    [SugarColumn(ColumnDescription = "图标", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? Icon { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    [SugarColumn(ColumnDescription = "备注", Length = 512, IsNullable = true)]
    [MaxLength(512)]
    public string? Remark { get; set; }
}