// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流步骤实例表 - 存储工作流中每个步骤的执行情况
/// </summary>
[SugarTable("WorkFlowStepInstance", "工作流-步骤实例表")]
[SugarIndex("i_{table}_ic_sc", nameof(InstanceCode), OrderByType.Asc, nameof(StepCode), OrderByType.Asc)]
[SugarIndex("i_{table}_iid_status", nameof(InstanceId), OrderByType.Asc, nameof(Status), OrderByType.Asc)]
[IncreTable]
public class WorkflowStepInstance : EntityTenant
{
    /// <summary>
    /// 关联的工作流实例ID
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流实例ID")]
    public long InstanceId { get; set; }

    /// <summary>
    /// WorkflowCore 实例编码
    /// </summary>
    [SugarColumn(ColumnDescription = "实例编码", Length = 64)]
    [MaxLength(64)]
    public string InstanceCode { get; set; }

    /// <summary>
    /// WorkflowCore 步骤Id（long 型）
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤ID")]
    public long StepId { get; set; }

    /// <summary>
    /// WorkflowCore 步骤编码/NodeId
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤编码", Length = 64)]
    [MaxLength(64)]
    public string StepCode { get; set; }

    /// <summary>
    /// 上级步骤Id
    /// </summary>
    [SugarColumn(ColumnDescription = "父节点Id", IsNullable = true)]
    public long? ParentStepId { get; set; }

    /// <summary>
    /// 上级步骤编码
    /// </summary>
    [SugarColumn(ColumnDescription = "父节点编码", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? ParentStepCode { get; set; }

    /// <summary>
    /// 步骤名称
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤名称", Length = 128)]
    [MaxLength(128)]
    public string StepName { get; set; }

    /// <summary>
    /// 步骤类型：start-开始, end-结束, userTask-用户任务, condition-条件判断, parallel-并行
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤类型", Length = 32)]
    [MaxLength(32)]
    public string StepType { get; set; }

    /// <summary>
    /// 状态：0-待执行, 1-执行中, 2-已完成, 3-已拒绝, 4-已跳过
    /// </summary>
    [SugarColumn(ColumnDescription = "状态")]
    public int Status { get; set; }

    /// <summary>
    /// 审批模式：single/all/any
    /// </summary>
    [SugarColumn(ColumnDescription = "审批模式", Length = 16, IsNullable = true)]
    [MaxLength(16)]
    public string? ApprovalMode { get; set; }

    /// <summary>
    /// 审批人范围类型：user/role/dept/custom
    /// </summary>
    [SugarColumn(ColumnDescription = "审批人范围类型", Length = 16, IsNullable = true)]
    [MaxLength(16)]
    public string? ApproverType { get; set; }

    /// <summary>
    /// 审批人配置JSON
    /// </summary>
    [SugarColumn(ColumnDescription = "审批配置", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? ApproverScope { get; set; }

    /// <summary>
    /// 审批人ID（多个用逗号分隔）
    /// </summary>
    [SugarColumn(ColumnDescription = "审批人ID", Length = 512)]
    [MaxLength(512)]
    public string? ApproverIds { get; set; }

    /// <summary>
    /// 当前审批人ID
    /// </summary>
    [SugarColumn(ColumnDescription = "当前审批人ID")]
    public long? CurrentApproverId { get; set; }

    /// <summary>
    /// 审批意见
    /// </summary>
    [SugarColumn(ColumnDescription = "审批意见", Length = 512)]
    [MaxLength(512)]
    public string? ApprovalComment { get; set; }

    /// <summary>
    /// 是否自动通过
    /// </summary>
    [SugarColumn(ColumnDescription = "是否自动通过")]
    public bool AutoPass { get; set; }

    /// <summary>
    /// 并行组编号
    /// </summary>
    [SugarColumn(ColumnDescription = "并行组编号", IsNullable = true)]
    public int? ParallelGroup { get; set; }

    /// <summary>
    /// 步骤数据（JSON格式）
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤数据", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string? StepData { get; set; }

    /// <summary>
    /// 期望完成时间
    /// </summary>
    [SugarColumn(ColumnDescription = "期望完成时间", IsNullable = true)]
    public DateTime? ExpectedCompleteTime { get; set; }

    /// <summary>
    /// 开始时间
    /// </summary>
    [SugarColumn(ColumnDescription = "开始时间", IsNullable = true)]
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 完成时间
    /// </summary>
    [SugarColumn(ColumnDescription = "完成时间", IsNullable = true)]
    public DateTime? CompleteTime { get; set; }

    /// <summary>
    /// 排序号
    /// </summary>
    [SugarColumn(ColumnDescription = "排序号")]
    public int Sort { get; set; }
}