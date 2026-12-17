// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// WorkflowCore 工作流实例持久化表
/// </summary>
[IgnoreTable]
[SugarTable("Workflow", "WorkflowCore工作流实例")]
public class WorkflowCoreWorkflow
{
    /// <summary>
    /// 持久化Id（主键）
    /// </summary>
    [SugarColumn(ColumnName = "PersistenceId", ColumnDescription = "持久化Id", IsPrimaryKey = true, IsIdentity = true)]
    public long PersistenceId { get; set; }

    /// <summary>
    /// 实例Id
    /// </summary>
    [SugarColumn(ColumnDescription = "实例Id", Length = 200)]
    [MaxLength(200)]
    public string InstanceId { get; set; }

    /// <summary>
    /// 版本
    /// </summary>
    [SugarColumn(ColumnDescription = "版本")]
    public int Version { get; set; }

    /// <summary>
    /// 工作流定义Id
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流定义Id", Length = 200)]
    [MaxLength(200)]
    public string WorkflowDefinitionId { get; set; }

    /// <summary>
    /// 引用
    /// </summary>
    [SugarColumn(ColumnDescription = "引用", Length = 200, IsNullable = true)]
    [MaxLength(200)]
    public string? Reference { get; set; }

    /// <summary>
    /// 描述
    /// </summary>
    [SugarColumn(ColumnDescription = "描述", Length = 500, IsNullable = true)]
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// 下次执行时间
    /// </summary>
    [SugarColumn(ColumnDescription = "下次执行时间", IsNullable = true)]
    public long? NextExecution { get; set; }

    /// <summary>
    /// 数据
    /// </summary>
    [SugarColumn(ColumnDescription = "数据", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? Data { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    [SugarColumn(ColumnDescription = "创建时间")]
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// 完成时间
    /// </summary>
    [SugarColumn(ColumnDescription = "完成时间", IsNullable = true)]
    public DateTime? CompleteTime { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    [SugarColumn(ColumnDescription = "状态")]
    public int Status { get; set; }
}