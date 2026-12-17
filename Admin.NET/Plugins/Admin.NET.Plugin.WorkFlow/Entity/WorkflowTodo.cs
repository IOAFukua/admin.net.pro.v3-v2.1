// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流待办任务表 - 存储待审批的任务
/// </summary>
[SugarTable("WorkFlowTodo", "工作流-待办任务表")]
[SugarIndex("i_{table}_user_status_type", nameof(TodoUserId), OrderByType.Asc, nameof(Status), OrderByType.Asc, nameof(TodoType), OrderByType.Asc)]
[SugarIndex("i_{table}_inst_step_user", nameof(InstanceId), OrderByType.Asc, nameof(StepInstanceId), OrderByType.Asc, nameof(TodoUserId), OrderByType.Asc)]
[SugarIndex("i_{table}_ic_sc", nameof(InstanceCode), OrderByType.Asc, nameof(StepCode), OrderByType.Asc)]
[IncreTable]
public class WorkflowTodo : EntityTenant
{
    /// <summary>
    /// 工作流实例ID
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
    /// WorkflowCore 定义编码
    /// </summary>
    [SugarColumn(ColumnDescription = "定义编码", Length = 64)]
    [MaxLength(64)]
    public string WorkflowCode { get; set; }

    /// <summary>
    /// 流程编码
    /// </summary>
    [SugarColumn(ColumnDescription = "流程编码", Length = 64)]
    [MaxLength(64)]
    public string FlowCode { get; set; }

    /// <summary>
    /// 工作流步骤实例ID
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流步骤实例ID")]
    public long StepInstanceId { get; set; }

    /// <summary>
    /// 步骤编码
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤编码", Length = 64)]
    [MaxLength(64)]
    public string StepCode { get; set; }

    /// <summary>
    /// 审批流程记录ID
    /// </summary>
    [SugarColumn(ColumnDescription = "审批流程记录ID")]
    public long? ApprovalFlowRecordId { get; set; }

    /// <summary>
    /// 表单记录Id
    /// </summary>
    [SugarColumn(ColumnDescription = "表单记录Id", IsNullable = true)]
    public long? FormRecordId { get; set; }

    /// <summary>
    /// 标题
    /// </summary>
    [SugarColumn(ColumnDescription = "标题", Length = 256)]
    [MaxLength(256)]
    public string Title { get; set; }

    /// <summary>
    /// 业务类型（如：请假、报销等）
    /// </summary>
    [SugarColumn(ColumnDescription = "业务类型", Length = 64)]
    [MaxLength(64)]
    public string? BusinessType { get; set; }

    /// <summary>
    /// 业务主键
    /// </summary>
    [SugarColumn(ColumnDescription = "业务Id", IsNullable = true)]
    public long? BusinessId { get; set; }

    /// <summary>
    /// 业务模块
    /// </summary>
    [SugarColumn(ColumnDescription = "业务模块", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? BusinessModule { get; set; }

    /// <summary>
    /// 业务数据（JSON格式）
    /// </summary>
    [SugarColumn(ColumnDescription = "业务数据", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string? BusinessData { get; set; }

    /// <summary>
    /// 待办类型：todo/cc/notify
    /// </summary>
    [SugarColumn(ColumnDescription = "待办类型", Length = 16)]
    [MaxLength(16)]
    public string TodoType { get; set; } = "todo";

    /// <summary>
    /// 待办人ID（审批人）
    /// </summary>
    [SugarColumn(ColumnDescription = "待办人ID")]
    public long TodoUserId { get; set; }

    /// <summary>
    /// 待办人姓名
    /// </summary>
    [SugarColumn(ColumnDescription = "待办人姓名", Length = 64)]
    [MaxLength(64)]
    public string TodoUserName { get; set; }

    /// <summary>
    /// 发起人ID
    /// </summary>
    [SugarColumn(ColumnDescription = "发起人ID")]
    public long StarterId { get; set; }

    /// <summary>
    /// 发起人姓名
    /// </summary>
    [SugarColumn(ColumnDescription = "发起人姓名", Length = 64)]
    [MaxLength(64)]
    public string StarterName { get; set; }

    /// <summary>
    /// 优先级（1-高 2-中 3-低）
    /// </summary>
    [SugarColumn(ColumnDescription = "优先级", IsNullable = true)]
    public int? Priority { get; set; }

    /// <summary>
    /// 状态：0-待处理, 1-已处理, 2-已拒绝
    /// </summary>
    [SugarColumn(ColumnDescription = "状态")]
    public int Status { get; set; }

    /// <summary>
    /// 截止时间
    /// </summary>
    [SugarColumn(ColumnDescription = "截止时间", IsNullable = true)]
    public DateTime? Deadline { get; set; }

    /// <summary>
    /// 是否已读
    /// </summary>
    [SugarColumn(ColumnDescription = "是否已读")]
    public bool IsRead { get; set; } = false;

    /// <summary>
    /// 阅读时间
    /// </summary>
    [SugarColumn(ColumnDescription = "阅读时间", IsNullable = true)]
    public DateTime? ReadTime { get; set; }

    /// <summary>
    /// 处理时间
    /// </summary>
    [SugarColumn(ColumnDescription = "处理时间", IsNullable = true)]
    public DateTime? HandleTime { get; set; }

    /// <summary>
    /// 待办入口地址
    /// </summary>
    [SugarColumn(ColumnDescription = "入口地址", Length = 256, IsNullable = true)]
    [MaxLength(256)]
    public string? ActionUrl { get; set; }

    /// <summary>
    /// 处理意见
    /// </summary>
    [SugarColumn(ColumnDescription = "处理意见", Length = 512)]
    [MaxLength(512)]
    public string? HandleComment { get; set; }

    /// <summary>
    /// 是否已转办
    /// </summary>
    [SugarColumn(ColumnDescription = "是否转办")]
    public bool IsTransferred { get; set; }
}