// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Application;

/// <summary>
/// 添加请假单输入
/// </summary>
public class AddLeaveInput
{
    /// <summary>
    /// 请假类型
    /// </summary>
    public string LeaveType { get; set; } = string.Empty;

    /// <summary>
    /// 开始时间
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// 结束时间
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// 请假天数
    /// </summary>
    public decimal Days { get; set; }

    /// <summary>
    /// 请假原因
    /// </summary>
    public string? Reason { get; set; }
}

/// <summary>
/// 提交请假单输入
/// </summary>
public class SubmitLeaveInput
{
    /// <summary>
    /// 请假单ID
    /// </summary>
    public long BusinessId { get; set; }

    /// <summary>
    /// 工作流定义ID（二选一）
    /// </summary>
    public long? DefinitionId { get; set; }

    /// <summary>
    /// 工作流编码（二选一）
    /// </summary>
    public string? WorkflowCode { get; set; }

    /// <summary>
    /// 提交审批备注
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 工作流回调输入
/// </summary>
public class WorkflowCallbackInput
{
    /// <summary>
    /// 工作流实例编码
    /// </summary>
    public string InstanceCode { get; set; } = string.Empty;

    /// <summary>
    /// 业务模块
    /// </summary>
    public string BusinessModule { get; set; } = string.Empty;

    /// <summary>
    /// 业务ID
    /// </summary>
    public long? BusinessId { get; set; }

    /// <summary>
    /// 是否通过
    /// </summary>
    public bool Approved { get; set; }

    /// <summary>
    /// 审批意见
    /// </summary>
    public string? Comment { get; set; }
}

/// <summary>
/// 请假单详情输出
/// </summary>
public class LeaveDetailOutput
{
    public long Id { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal Days { get; set; }
    public string? Reason { get; set; }
    public string ApplicantName { get; set; } = string.Empty;
    public string? DeptName { get; set; }
    public int Status { get; set; }
    public int? WorkflowStatus { get; set; }
    public string? WorkflowComment { get; set; }
    public DateTime? WorkflowCompleteTime { get; set; }
    public string? Remark { get; set; }
    public string? WorkflowInstanceCode { get; set; }
    public string? WorkflowStatusText { get; set; }
}

/// <summary>
/// 请假单分页查询输入
/// </summary>
public class LeavePageInput : BasePageInput
{
    /// <summary>
    /// 请假类型
    /// </summary>
    public string? LeaveType { get; set; }

    /// <summary>
    /// 工作流状态
    /// </summary>
    public int? WorkflowStatus { get; set; }

    /// <summary>
    /// 业务状态
    /// </summary>
    public int? Status { get; set; }
}

/// <summary>
/// 请假单分页输出
/// </summary>
public class LeavePageOutput
{
    public long Id { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal Days { get; set; }
    public string? Reason { get; set; }
    public string ApplicantName { get; set; } = string.Empty;
    public string? DeptName { get; set; }
    public int Status { get; set; }
    public int? WorkflowStatus { get; set; }
    public string? WorkflowInstanceCodes { get; set; }
}

/// <summary>
/// 更新请假单输入
/// </summary>
public class UpdateLeaveInput
{
    /// <summary>
    /// 请假单ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 请假类型
    /// </summary>
    public string LeaveType { get; set; } = string.Empty;

    /// <summary>
    /// 开始时间
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// 结束时间
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// 请假天数
    /// </summary>
    public decimal Days { get; set; }

    /// <summary>
    /// 请假原因
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 删除请假单输入
/// </summary>
public class DeleteLeaveInput
{
    /// <summary>
    /// 请假单ID
    /// </summary>
    public long Id { get; set; }
}

/// <summary>
/// 修改请假单备注输入（供工作流任务节点 / 回调测试使用）
/// </summary>
public class UpdateLeaveRemarkInput
{
    /// <summary>
    /// 请假单ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 请假单业务数据输出（用于工作流表单填充）
/// </summary>
public class LeaveBusinessDataOutput
{
    /// <summary>
    /// 业务ID
    /// </summary>
    public long BusinessId { get; set; }

    /// <summary>
    /// 请假类型
    /// </summary>
    public string LeaveType { get; set; } = string.Empty;

    /// <summary>
    /// 开始时间（字符串格式）
    /// </summary>
    public string StartTime { get; set; } = string.Empty;

    /// <summary>
    /// 结束时间（字符串格式）
    /// </summary>
    public string EndTime { get; set; } = string.Empty;

    /// <summary>
    /// 请假天数
    /// </summary>
    public decimal Days { get; set; }

    /// <summary>
    /// 请假原因
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// 申请人姓名
    /// </summary>
    public string ApplicantName { get; set; } = string.Empty;

    /// <summary>
    /// 部门名称
    /// </summary>
    public string? DeptName { get; set; }

    /// <summary>
    /// 表单数据JSON（用于直接填充工作流表单）
    /// </summary>
    public string FormDataJson { get; set; } = string.Empty;
}