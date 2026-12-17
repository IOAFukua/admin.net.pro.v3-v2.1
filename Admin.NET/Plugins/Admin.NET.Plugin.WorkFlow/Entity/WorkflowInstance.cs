// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流实例表 - 存储 WorkflowCore 的工作流实例 InstanceId
/// </summary>
[SugarTable("WorkFlowInstance", "工作流-实例表")]
[SugarIndex("u_{table}_ic", nameof(InstanceCode), OrderByType.Asc, IsUnique = true)]
[SugarIndex("i_{table}_wci", nameof(WorkflowCoreInstanceId), OrderByType.Asc)]
[SugarIndex("i_{table}_fs", nameof(FlowId), OrderByType.Asc, nameof(Status), OrderByType.Asc)]
[SugarIndex("i_{table}_starter", nameof(StarterId), OrderByType.Asc, nameof(StartTime), OrderByType.Desc)]
[SugarIndex("i_{table}_biz", nameof(BusinessModule), OrderByType.Asc, nameof(BusinessId), OrderByType.Asc)]
[IncreTable]
public class WorkflowInstance : EntityTenant
{
    /// <summary>
    /// WorkflowCore 实例编码（自定义业务编码）
    /// </summary>
    [SugarColumn(ColumnDescription = "实例编码", Length = 64)]
    [MaxLength(64)]
    public string InstanceCode { get; set; }

    /// <summary>
    /// WorkflowCore 内部实例ID（Guid格式）
    /// </summary>
    [SugarColumn(ColumnDescription = "WorkflowCore实例ID", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? WorkflowCoreInstanceId { get; set; }

    /// <summary>
    /// 工作流定义表主键
    /// </summary>
    [SugarColumn(ColumnDescription = "定义Id")]
    public long DefinitionId { get; set; }

    /// <summary>
    /// WorkflowCore 定义编码
    /// </summary>
    [SugarColumn(ColumnDescription = "定义编码", Length = 64)]
    [MaxLength(64)]
    public string WorkflowCode { get; set; }

    /// <summary>
    /// 版本号
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号")]
    public int Version { get; set; }

    /// <summary>
    /// 状态：0-待执行, 1-运行中, 2-已完成, 3-已终止, 4-已暂停
    /// </summary>
    [SugarColumn(ColumnDescription = "状态")]
    public int Status { get; set; }

    /// <summary>
    /// 所属流程Id
    /// </summary>
    [SugarColumn(ColumnDescription = "流程Id")]
    public long FlowId { get; set; }

    /// <summary>
    /// 流程编码
    /// </summary>
    [SugarColumn(ColumnDescription = "流程编码", Length = 64)]
    [MaxLength(64)]
    public string FlowCode { get; set; }

    /// <summary>
    /// 流程记录Id
    /// </summary>
    [SugarColumn(ColumnDescription = "流程记录Id", IsNullable = true)]
    public long? FlowRecordId { get; set; }

    /// <summary>
    /// 关联的审批流程记录ID
    /// </summary>
    [SugarColumn(ColumnDescription = "关联的审批流程记录ID")]
    public long? ApprovalFlowRecordId { get; set; }

    /// <summary>
    /// 表单记录Id
    /// </summary>
    [SugarColumn(ColumnDescription = "表单记录Id", IsNullable = true)]
    public long? FormRecordId { get; set; }

    /// <summary>
    /// 表单编码
    /// </summary>
    [SugarColumn(ColumnDescription = "表单编码", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? FormCode { get; set; }

    /// <summary>
    /// 发起人Id
    /// </summary>
    [SugarColumn(ColumnDescription = "发起人Id")]
    public long StarterId { get; set; }

    /// <summary>
    /// 发起人姓名
    /// </summary>
    [SugarColumn(ColumnDescription = "发起人姓名", Length = 64)]
    [MaxLength(64)]
    public string StarterName { get; set; }

    /// <summary>
    /// 发起人部门
    /// </summary>
    [SugarColumn(ColumnDescription = "发起人部门", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? StarterDeptName { get; set; }

    /// <summary>
    /// 当前步骤Id
    /// </summary>
    [SugarColumn(ColumnDescription = "当前步骤Id", IsNullable = true)]
    public long? CurrentStepInstanceId { get; set; }

    /// <summary>
    /// 业务模块（如：Leave、Expense、Purchase）
    /// </summary>
    [SugarColumn(ColumnDescription = "业务模块", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? BusinessModule { get; set; }

    /// <summary>
    /// 业务ID（业务表的主键ID）
    /// </summary>
    [SugarColumn(ColumnDescription = "业务Id", IsNullable = true)]
    public long? BusinessId { get; set; }

    /// <summary>
    /// 业务数据（JSON格式）
    /// </summary>
    [SugarColumn(ColumnDescription = "业务数据", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string? BusinessData { get; set; }

    /// <summary>
    /// 工作流数据（JSON格式）
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流数据", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string? WorkflowData { get; set; }

    /// <summary>
    /// 启动时间
    /// </summary>
    [SugarColumn(ColumnDescription = "启动时间")]
    public DateTime StartTime { get; set; }

    /// <summary>
    /// 完成时间
    /// </summary>
    [SugarColumn(ColumnDescription = "完成时间", IsNullable = true)]
    public DateTime? CompleteTime { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    [SugarColumn(ColumnDescription = "备注", Length = 256)]
    [MaxLength(256)]
    public string? Remark { get; set; }
}