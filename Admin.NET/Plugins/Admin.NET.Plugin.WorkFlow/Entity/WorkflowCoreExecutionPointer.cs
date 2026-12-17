// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// WorkflowCore 执行指针表
/// </summary>
[IgnoreTable]
[SugarTable("ExecutionPointer", "WorkflowCore执行指针")]
public class WorkflowCoreExecutionPointer
{
    /// <summary>
    /// 持久化Id（主键）
    /// </summary>
    [SugarColumn(ColumnName = "PersistenceId", ColumnDescription = "持久化Id", IsPrimaryKey = true, IsIdentity = true)]
    public long PersistenceId { get; set; }

    /// <summary>
    /// 工作流Id
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流Id")]
    public long WorkflowId { get; set; }

    /// <summary>
    /// 执行指针Id
    /// </summary>
    [SugarColumn(ColumnDescription = "执行指针Id", Length = 50)]
    [MaxLength(50)]
    public string Id { get; set; }

    /// <summary>
    /// 步骤Id
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤Id")]
    public int StepId { get; set; }

    /// <summary>
    /// 是否激活
    /// </summary>
    [SugarColumn(ColumnDescription = "是否激活")]
    public bool Active { get; set; }

    /// <summary>
    /// 休眠直到
    /// </summary>
    [SugarColumn(ColumnDescription = "休眠直到", IsNullable = true)]
    public DateTime? SleepUntil { get; set; }

    /// <summary>
    /// 持久化数据
    /// </summary>
    [SugarColumn(ColumnDescription = "持久化数据", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? PersistenceData { get; set; }

    /// <summary>
    /// 开始时间
    /// </summary>
    [SugarColumn(ColumnDescription = "开始时间", IsNullable = true)]
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 结束时间
    /// </summary>
    [SugarColumn(ColumnDescription = "结束时间", IsNullable = true)]
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// 事件名称
    /// </summary>
    [SugarColumn(ColumnDescription = "事件名称", Length = 100, IsNullable = true)]
    [MaxLength(100)]
    public string? EventName { get; set; }

    /// <summary>
    /// 事件键
    /// </summary>
    [SugarColumn(ColumnDescription = "事件键", Length = 100, IsNullable = true)]
    [MaxLength(100)]
    public string? EventKey { get; set; }

    /// <summary>
    /// 事件是否已发布
    /// </summary>
    [SugarColumn(ColumnDescription = "事件是否已发布")]
    public bool EventPublished { get; set; }

    /// <summary>
    /// 事件数据
    /// </summary>
    [SugarColumn(ColumnDescription = "事件数据", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? EventData { get; set; }

    /// <summary>
    /// 步骤名称
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤名称", Length = 100, IsNullable = true)]
    [MaxLength(100)]
    public string? StepName { get; set; }

    /// <summary>
    /// 重试次数
    /// </summary>
    [SugarColumn(ColumnDescription = "重试次数")]
    public int RetryCount { get; set; }

    /// <summary>
    /// 子节点
    /// </summary>
    [SugarColumn(ColumnDescription = "子节点", Length = 1000, IsNullable = true)]
    [MaxLength(1000)]
    public string? Children { get; set; }

    /// <summary>
    /// 上下文项
    /// </summary>
    [SugarColumn(ColumnDescription = "上下文项", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? ContextItem { get; set; }

    /// <summary>
    /// 前置节点Id
    /// </summary>
    [SugarColumn(ColumnDescription = "前置节点Id", Length = 100, IsNullable = true)]
    [MaxLength(100)]
    public string? PredecessorId { get; set; }

    /// <summary>
    /// 结果
    /// </summary>
    [SugarColumn(ColumnDescription = "结果", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? Outcome { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    [SugarColumn(ColumnDescription = "状态")]
    public int Status { get; set; }

    /// <summary>
    /// 作用域
    /// </summary>
    [SugarColumn(ColumnDescription = "作用域", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? Scope { get; set; }
}