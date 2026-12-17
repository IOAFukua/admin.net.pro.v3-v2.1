// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 启动工作流输入
/// </summary>
public class StartWorkflowInput
{
    /// <summary>
    /// 工作流定义Id（二选一）
    /// </summary>
    public long? DefinitionId { get; set; }

    /// <summary>
    /// 工作流定义编码（二选一）
    /// </summary>
    public string? WorkflowCode { get; set; }

    /// <summary>
    /// 表单数据（JSON格式，如有表单）
    /// </summary>
    public string? FormData { get; set; }

    /// <summary>
    /// 业务关联Id（可选）
    /// </summary>
    public long? BusinessId { get; set; }

    /// <summary>
    /// 业务模块（可选）
    /// </summary>
    public string? BusinessModule { get; set; }

    /// <summary>
    /// 业务数据（JSON格式，可选）
    /// </summary>
    public string? BusinessData { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 启动工作流输出
/// </summary>
public class StartWorkflowOutput
{
    /// <summary>
    /// 实例Id
    /// </summary>
    public long InstanceId { get; set; }

    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; }

    /// <summary>
    /// 工作流编码
    /// </summary>
    public string WorkflowCode { get; set; }

    /// <summary>
    /// 流程名称
    /// </summary>
    public string FlowName { get; set; }

    /// <summary>
    /// 表单记录Id
    /// </summary>
    public long? FormRecordId { get; set; }
}

/// <summary>
/// 工作流实例分页查询
/// </summary>
public class WorkflowInstancePageInput : BasePageInput
{
    /// <summary>
    /// 关键字（流程名称/实例编码）
    /// </summary>
    public new string? Keyword { get; set; }

    /// <summary>
    /// 流程Id
    /// </summary>
    public long? FlowId { get; set; }

    /// <summary>
    /// 工作流编码
    /// </summary>
    public string? WorkflowCode { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public int? Status { get; set; }

    /// <summary>
    /// 发起人Id
    /// </summary>
    public long? StarterId { get; set; }
}

/// <summary>
/// 工作流实例输出
/// </summary>
public class WorkflowInstanceOutput
{
    /// <summary>
    /// 实例Id
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; }

    /// <summary>
    /// 定义Id
    /// </summary>
    public long DefinitionId { get; set; }

    /// <summary>
    /// 工作流编码
    /// </summary>
    public string WorkflowCode { get; set; }

    /// <summary>
    /// 版本号
    /// </summary>
    public int Version { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 流程Id
    /// </summary>
    public long FlowId { get; set; }

    /// <summary>
    /// 流程编码
    /// </summary>
    public string FlowCode { get; set; }

    /// <summary>
    /// 流程名称
    /// </summary>
    public string FlowName { get; set; }

    /// <summary>
    /// 表单记录Id
    /// </summary>
    public long? FormRecordId { get; set; }

    /// <summary>
    /// 发起人Id
    /// </summary>
    public long StarterId { get; set; }

    /// <summary>
    /// 发起人姓名
    /// </summary>
    public string StarterName { get; set; }

    /// <summary>
    /// 发起人部门
    /// </summary>
    public string? StarterDeptName { get; set; }

    /// <summary>
    /// 当前步骤Id
    /// </summary>
    public long? CurrentStepInstanceId { get; set; }

    /// <summary>
    /// 业务模块
    /// </summary>
    public string? BusinessModule { get; set; }

    /// <summary>
    /// 业务ID
    /// </summary>
    public long? BusinessId { get; set; }

    /// <summary>
    /// 启动时间
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// 完成时间
    /// </summary>
    public DateTime? CompleteTime { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 工作流实例详情输出
/// </summary>
public class WorkflowInstanceDetailOutput : WorkflowInstanceOutput
{
    /// <summary>
    /// 业务数据
    /// </summary>
    public string? BusinessData { get; set; }

    /// <summary>
    /// 工作流数据
    /// </summary>
    public string? WorkflowData { get; set; }

    /// <summary>
    /// 表单记录
    /// </summary>
    public WorkflowFormRecordOutput? FormRecord { get; set; }
}

/// <summary>
/// 工作流步骤输出
/// </summary>
public class WorkflowStepOutput
{
    /// <summary>
    /// 步骤实例Id
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; }

    /// <summary>
    /// 步骤Id
    /// </summary>
    public long StepId { get; set; }

    /// <summary>
    /// 步骤编码
    /// </summary>
    public string StepCode { get; set; }

    /// <summary>
    /// 父节点Id
    /// </summary>
    public long? ParentStepId { get; set; }

    /// <summary>
    /// 父节点编码
    /// </summary>
    public string? ParentStepCode { get; set; }

    /// <summary>
    /// 步骤名称
    /// </summary>
    public string StepName { get; set; }

    /// <summary>
    /// 步骤类型
    /// </summary>
    public string StepType { get; set; }

    /// <summary>
    /// 状态：0-待执行, 1-执行中, 2-已完成, 3-已拒绝, 4-已跳过
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 审批模式
    /// </summary>
    public string? ApprovalMode { get; set; }

    /// <summary>
    /// 审批人范围类型
    /// </summary>
    public string? ApproverType { get; set; }

    /// <summary>
    /// 审批人ID（多个用逗号分隔）
    /// </summary>
    public string? ApproverIds { get; set; }

    /// <summary>
    /// 当前审批人ID
    /// </summary>
    public long? CurrentApproverId { get; set; }

    /// <summary>
    /// 审批意见
    /// </summary>
    public string? ApprovalComment { get; set; }

    /// <summary>
    /// 是否自动通过
    /// </summary>
    public bool AutoPass { get; set; }

    /// <summary>
    /// 并行组编号
    /// </summary>
    public int? ParallelGroup { get; set; }

    /// <summary>
    /// 期望完成时间
    /// </summary>
    public DateTime? ExpectedCompleteTime { get; set; }

    /// <summary>
    /// 开始时间
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 完成时间
    /// </summary>
    public DateTime? CompleteTime { get; set; }

    /// <summary>
    /// 排序号
    /// </summary>
    public int Sort { get; set; }

    /// <summary>
    /// 子步骤列表（树形结构）
    /// </summary>
    public List<WorkflowStepOutput>? Children { get; set; }

    /// <summary>
    /// 关联的待办任务列表
    /// </summary>
    public List<WorkflowStepTodoInfo>? Todos { get; set; }
}

/// <summary>
/// 步骤关联的待办任务信息
/// </summary>
public class WorkflowStepTodoInfo
{
    /// <summary>
    /// 待办任务Id
    /// </summary>
    public long TodoId { get; set; }

    /// <summary>
    /// 待办人ID
    /// </summary>
    public long TodoUserId { get; set; }

    /// <summary>
    /// 待办人姓名
    /// </summary>
    public string TodoUserName { get; set; }

    /// <summary>
    /// 状态：0-待处理, 1-已处理, 2-已拒绝
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 待办类型：todo/cc/notify
    /// </summary>
    public string? TodoType { get; set; }

    /// <summary>
    /// 处理时间
    /// </summary>
    public DateTime? HandleTime { get; set; }

    /// <summary>
    /// 处理意见
    /// </summary>
    public string? HandleComment { get; set; }
}

/// <summary>
/// 工作流执行日志输出
/// </summary>
public class WorkflowExecutionLogOutput
{
    /// <summary>
    /// 日志Id
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 实例ID
    /// </summary>
    public long InstanceId { get; set; }

    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; }

    /// <summary>
    /// 步骤ID
    /// </summary>
    public long? StepId { get; set; }

    /// <summary>
    /// 步骤编码
    /// </summary>
    public string? StepCode { get; set; }

    /// <summary>
    /// 流程Id
    /// </summary>
    public long? FlowId { get; set; }

    /// <summary>
    /// 流程编码
    /// </summary>
    public string? FlowCode { get; set; }

    /// <summary>
    /// 工作流编码
    /// </summary>
    public string? WorkflowCode { get; set; }

    /// <summary>
    /// 操作类型
    /// </summary>
    public string ActionType { get; set; }

    /// <summary>
    /// 操作人ID
    /// </summary>
    public long? OperatorId { get; set; }

    /// <summary>
    /// 操作人姓名
    /// </summary>
    public string? OperatorName { get; set; }

    /// <summary>
    /// 操作内容
    /// </summary>
    public string? ActionContent { get; set; }

    /// <summary>
    /// 操作数据
    /// </summary>
    public string? ActionData { get; set; }

    /// <summary>
    /// 执行结果
    /// </summary>
    public string? Result { get; set; }

    /// <summary>
    /// 错误信息
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime? CreateTime { get; set; }
}

/// <summary>
/// 表单记录输出
/// </summary>
public class WorkflowFormRecordOutput
{
    public long Id { get; set; }

    public long FormId { get; set; }

    public string FormCode { get; set; } = string.Empty;

    public int FormVersion { get; set; }

    public string? FormName { get; set; }

    public string? FormType { get; set; }

    public string? SchemaJson { get; set; }

    public string? UiSchemaJson { get; set; }

    public string? RuleJson { get; set; }

    public string FormData { get; set; } = "{}";

    public DateTime SubmitTime { get; set; }

    public string SubmitterName { get; set; } = string.Empty;
}

/// <summary>
/// 流程控制操作输入（取消/暂停/恢复）
/// </summary>
public class WorkflowControlInput
{
    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; }

    /// <summary>
    /// 备注/原因
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 流程控制操作输出
/// </summary>
public class WorkflowControlOutput
{
    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 消息
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; }

    /// <summary>
    /// 操作类型
    /// </summary>
    public string ActionType { get; set; }

    /// <summary>
    /// 实例状态
    /// </summary>
    public int Status { get; set; }
}

/// <summary>
/// 流程全部节点信息输出
/// </summary>
public class WorkflowAllNodesOutput
{
    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; }

    /// <summary>
    /// 流程Id
    /// </summary>
    public long FlowId { get; set; }

    /// <summary>
    /// 流程名称
    /// </summary>
    public string FlowName { get; set; }

    /// <summary>
    /// 流程设计 JSON
    /// </summary>
    public string? FlowJson { get; set; }

    /// <summary>
    /// 所有节点定义列表
    /// </summary>
    public List<WorkflowFlowNodeOutput> AllNodes { get; set; } = new();

    /// <summary>
    /// 已执行的步骤列表
    /// </summary>
    public List<WorkflowExecutedStepOutput> ExecutedSteps { get; set; } = new();
}

/// <summary>
/// 流程节点定义输出
/// </summary>
public class WorkflowFlowNodeOutput
{
    /// <summary>
    /// 节点Id
    /// </summary>
    public string NodeId { get; set; }

    /// <summary>
    /// 节点类型
    /// </summary>
    public string NodeType { get; set; }

    /// <summary>
    /// 节点文本
    /// </summary>
    public string NodeText { get; set; }

    /// <summary>
    /// X坐标
    /// </summary>
    public double? X { get; set; }

    /// <summary>
    /// Y坐标
    /// </summary>
    public double? Y { get; set; }

    /// <summary>
    /// 节点属性（JSON格式）
    /// </summary>
    public string? Properties { get; set; }

    /// <summary>
    /// 审批模式（如：or-或签，and-会签，sequence-依次审批）
    /// </summary>
    public string? ApprovalMode { get; set; }

    /// <summary>
    /// 审批人类型（如：user-指定用户，dept-部门，role-角色）
    /// </summary>
    public string? ApproverType { get; set; }

    /// <summary>
    /// 审批人ID列表（逗号分隔）
    /// </summary>
    public string? ApproverIds { get; set; }

    /// <summary>
    /// 审批人姓名列表（逗号分隔）
    /// </summary>
    public string? ApproverNames { get; set; }

    /// <summary>
    /// 部门ID列表（逗号分隔）
    /// </summary>
    public string? DeptIds { get; set; }

    /// <summary>
    /// 角色ID列表（逗号分隔）
    /// </summary>
    public string? RoleIds { get; set; }
}

/// <summary>
/// 已执行步骤输出
/// </summary>
public class WorkflowExecutedStepOutput
{
    /// <summary>
    /// 步骤实例Id
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 步骤Id
    /// </summary>
    public long StepId { get; set; }

    /// <summary>
    /// 步骤编码
    /// </summary>
    public string StepCode { get; set; }

    /// <summary>
    /// 步骤名称
    /// </summary>
    public string StepName { get; set; }

    /// <summary>
    /// 步骤类型
    /// </summary>
    public string StepType { get; set; }

    /// <summary>
    /// 状态：0-待执行, 1-执行中, 2-已完成, 3-已拒绝, 4-已跳过
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 审批模式
    /// </summary>
    public string? ApprovalMode { get; set; }

    /// <summary>
    /// 审批人范围类型
    /// </summary>
    public string? ApproverType { get; set; }

    /// <summary>
    /// 审批人ID（多个用逗号分隔）
    /// </summary>
    public string? ApproverIds { get; set; }

    /// <summary>
    /// 当前审批人ID
    /// </summary>
    public long? CurrentApproverId { get; set; }

    /// <summary>
    /// 审批意见
    /// </summary>
    public string? ApprovalComment { get; set; }

    /// <summary>
    /// 开始时间
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 完成时间
    /// </summary>
    public DateTime? CompleteTime { get; set; }

    /// <summary>
    /// 关联的待办任务列表
    /// </summary>
    public List<WorkflowStepTodoInfo>? Todos { get; set; }
}