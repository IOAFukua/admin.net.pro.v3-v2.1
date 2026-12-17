// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 待办任务分页查询输入
/// </summary>
public class WorkflowTodoPageInput : BasePageInput
{
    /// <summary>
    /// 关键字（标题/流程名称/实例编码）
    /// </summary>
    public new string? Keyword { get; set; }

    /// <summary>
    /// 状态：0-待处理, 1-已处理, 2-已拒绝
    /// </summary>
    public int? Status { get; set; }

    /// <summary>
    /// 待办类型：todo/cc/notify
    /// </summary>
    public string? TodoType { get; set; }

    /// <summary>
    /// 优先级（1-高 2-中 3-低）
    /// </summary>
    public int? Priority { get; set; }

    /// <summary>
    /// 流程Id
    /// </summary>
    public long? FlowId { get; set; }

    /// <summary>
    /// 工作流编码
    /// </summary>
    public string? WorkflowCode { get; set; }

    /// <summary>
    /// 业务类型
    /// </summary>
    public string? BusinessType { get; set; }

    /// <summary>
    /// 业务模块
    /// </summary>
    public string? BusinessModule { get; set; }

    /// <summary>
    /// 是否只查询已办任务（已处理和已拒绝，Status != 0）
    /// true-只返回已办任务，false/null-返回所有状态的任务
    /// </summary>
    public bool? IsCompleted { get; set; }
}

/// <summary>
/// 待办任务输出
/// </summary>
public class WorkflowTodoOutput
{
    /// <summary>
    /// 待办Id
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 工作流实例ID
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
    /// 流程编码
    /// </summary>
    public string FlowCode { get; set; }

    /// <summary>
    /// 流程Id
    /// </summary>
    public long FlowId { get; set; }

    /// <summary>
    /// 流程名称
    /// </summary>
    public string FlowName { get; set; }

    /// <summary>
    /// 流程分类
    /// </summary>
    public string? FlowCategory { get; set; }

    /// <summary>
    /// 工作流步骤实例ID
    /// </summary>
    public long StepInstanceId { get; set; }

    /// <summary>
    /// 步骤编码
    /// </summary>
    public string StepCode { get; set; }

    /// <summary>
    /// 步骤名称
    /// </summary>
    public string? StepName { get; set; }

    /// <summary>
    /// 审批模式
    /// </summary>
    public string? ApprovalMode { get; set; }

    /// <summary>
    /// 标题
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// 业务类型
    /// </summary>
    public string? BusinessType { get; set; }

    /// <summary>
    /// 业务Id
    /// </summary>
    public long? BusinessId { get; set; }

    /// <summary>
    /// 业务模块
    /// </summary>
    public string? BusinessModule { get; set; }

    /// <summary>
    /// 待办类型：todo/cc/notify
    /// </summary>
    public string TodoType { get; set; }

    /// <summary>
    /// 待办人ID
    /// </summary>
    public long TodoUserId { get; set; }

    /// <summary>
    /// 待办人姓名
    /// </summary>
    public string TodoUserName { get; set; }

    /// <summary>
    /// 发起人ID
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
    /// 优先级（1-高 2-中 3-低）
    /// </summary>
    public int? Priority { get; set; }

    /// <summary>
    /// 状态：0-待处理, 1-已处理, 2-已拒绝
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 截止时间
    /// </summary>
    public DateTime? Deadline { get; set; }

    /// <summary>
    /// 是否已读
    /// </summary>
    public bool IsRead { get; set; }

    /// <summary>
    /// 阅读时间
    /// </summary>
    public DateTime? ReadTime { get; set; }

    /// <summary>
    /// 处理时间
    /// </summary>
    public DateTime? HandleTime { get; set; }

    /// <summary>
    /// 待办入口地址
    /// </summary>
    public string? ActionUrl { get; set; }

    /// <summary>
    /// 处理意见
    /// </summary>
    public string? HandleComment { get; set; }

    /// <summary>
    /// 是否已转办
    /// </summary>
    public bool IsTransferred { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime? CreateTime { get; set; }

    /// <summary>
    /// 实例启动时间
    /// </summary>
    public DateTime? InstanceStartTime { get; set; }
}

/// <summary>
/// 审批工作流输入
/// </summary>
public class ApproveWorkflowInput
{
    /// <summary>
    /// 待办任务Id（二选一）
    /// </summary>
    public long? TodoId { get; set; }

    /// <summary>
    /// 实例编码（二选一）
    /// </summary>
    public string? InstanceCode { get; set; }

    /// <summary>
    /// 步骤编码
    /// </summary>
    public string? StepCode { get; set; }

    /// <summary>
    /// 操作类型：approve-同意, reject-拒绝, transfer-转办
    /// </summary>
    public string Action { get; set; }

    /// <summary>
    /// 审批意见
    /// </summary>
    public string? Comment { get; set; }

    /// <summary>
    /// 转办目标用户ID（转办时必填）
    /// </summary>
    public long? NextApproverId { get; set; }

    /// <summary>
    /// 转办目标用户姓名（转办时可选，用于记录）
    /// </summary>
    public string? NextApproverName { get; set; }
}

/// <summary>
/// 审批工作流输出
/// </summary>
public class ApproveWorkflowOutput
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
    /// 待办任务Id
    /// </summary>
    public long TodoId { get; set; }

    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; }

    /// <summary>
    /// 操作类型
    /// </summary>
    public string Action { get; set; }
}