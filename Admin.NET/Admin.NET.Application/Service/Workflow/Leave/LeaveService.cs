// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Admin.NET.Plugin.WorkFlow;
using Furion.DatabaseAccessor;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Admin.NET.Application;

/// <summary>
/// 请假单服务（工作流业务模块集成示例）
/// </summary>
/// <remarks>
/// 这是一个完整的工作流业务模块服务示例，展示了如何：
/// 1. 创建业务数据后发起工作流
/// 2. 工作流完成后回写业务数据状态
/// 3. 查询业务数据关联的工作流信息
/// </remarks>
[ApiDescriptionSettings(ApplicationConst.GroupName, Order = 100, Description = "请假单管理（工作流示例）")]
[Route("api/demo/leave")]
public class LeaveService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<Leave> _leaveRep;
    private readonly SqlSugarRepository<WorkflowInstance> _instanceRep;
    private readonly WorkflowInstanceService _workflowInstanceService;
    private readonly IWorkflowCoreService _workflowCoreService;
    private readonly ILogger<LeaveService> _logger;

    public LeaveService(
        SqlSugarRepository<Leave> leaveRep,
        SqlSugarRepository<WorkflowInstance> instanceRep,
        WorkflowInstanceService workflowInstanceService,
        IWorkflowCoreService workflowCoreService,
        ILogger<LeaveService> logger)
    {
        _leaveRep = leaveRep;
        _instanceRep = instanceRep;
        _workflowInstanceService = workflowInstanceService;
        _workflowCoreService = workflowCoreService;
        _logger = logger;
    }

    /// <summary>
    /// 创建请假单
    /// </summary>
    [HttpPost("add")]
    [UnitOfWork]
    public async Task<long> AddLeave([FromBody] AddLeaveInput input)
    {
        var (userId, _, userName, deptName) = WorkflowUserHelper.GetCurrentUser();

        var leave = new Leave
        {
            LeaveType = input.LeaveType,
            StartTime = input.StartTime,
            EndTime = input.EndTime,
            Days = input.Days,
            Reason = input.Reason,
            ApplicantId = userId,
            ApplicantName = userName,
            DeptName = deptName,
            Status = 0, // 0-草稿
            WorkflowStatus = 0 // 0-未提交
        };

        leave.Id = await _leaveRep.AsInsertable(leave).ExecuteReturnSnowflakeIdAsync();

        _logger.LogInformation("创建请假单成功 - LeaveId: {LeaveId}, Applicant: {Applicant}", leave.Id, userName);

        return leave.Id;
    }

    /// <summary>
    /// 提交请假单并发起工作流
    /// </summary>
    /// <remarks>
    /// 这是从业务模块发起工作流的标准流程：
    /// 1. 更新业务数据状态为"已提交"
    /// 2. 调用工作流服务发起流程
    /// 3. 保存工作流实例编码到业务数据
    /// </remarks>
    [HttpPost("submit")]
    public async Task<StartWorkflowOutput> SubmitLeave([FromBody] SubmitLeaveInput input)
    {
        // 1. 获取请假单
        var leave = await _leaveRep.GetByIdAsync(input.BusinessId)
            ?? throw Oops.Bah("请假单不存在");

        if (leave.Status != 0)
            throw Oops.Bah("请假单已提交，不能重复提交");

        var originalStatus = leave.Status;
        var originalWorkflowStatus = leave.WorkflowStatus;
        var originalWorkflowInstanceCodes = leave.WorkflowInstanceCodes;

        // 2. 更新请假单状态
        leave.Status = 1; // 1-已提交
        leave.WorkflowStatus = 1; // 1-审批中
        await _leaveRep.UpdateAsync(leave);

        // 3. 准备工作流表单数据（将业务数据转换为JSON）
        // 注意：字段名使用首字母小写的驼峰命名，与实体属性名对应（如 Days -> days）
        // 这样条件表达式可以使用实体属性名（Days）或小写字段名（days）都能正确匹配
        var formData = new
        {
            LeaveType = leave.LeaveType,
            StartTime = leave.StartTime.ToString("yyyy-MM-dd HH:mm:ss"),
            EndTime = leave.EndTime.ToString("yyyy-MM-dd HH:mm:ss"),
            Days = leave.Days,
            Reason = leave.Reason,
            ApplicantName = leave.ApplicantName,
            DeptName = leave.DeptName
        };

        // 4. 发起工作流
        var workflowInput = new StartWorkflowInput
        {
            DefinitionId = input.DefinitionId, // 工作流定义ID（可选，也可以使用WorkflowCode）
            WorkflowCode = input.WorkflowCode, // 工作流编码（可选）
            BusinessModule = BusinessModuleConst.Leave, // 业务模块（必须）
            BusinessId = leave.Id, // 业务ID（必须）
            FormData = JsonSerializer.Serialize(formData), // 表单数据
            Remark = string.IsNullOrWhiteSpace(input.Remark)
                ? $"请假单审批：{leave.LeaveType}，{leave.Days}天"
                : input.Remark
        };

        StartWorkflowOutput result;
        try
        {
            result = await _workflowInstanceService.StartWorkflow(workflowInput);
        }
        catch
        {
            leave.Status = originalStatus;
            leave.WorkflowStatus = originalWorkflowStatus;
            leave.WorkflowInstanceCodes = originalWorkflowInstanceCodes;
            await _leaveRep.UpdateAsync(leave);
            throw;
        }

        // 5. 保存工作流实例编码到业务数据
        leave.WorkflowInstanceCodes = result.InstanceCode;
        await _leaveRep.UpdateAsync(leave);

        // _logger.LogInformation("提交请假单并发起工作流成功 - LeaveId: {LeaveId}, InstanceCode: {InstanceCode}",
        //     leave.Id, result.InstanceCode);

        return result;
    }

    /// <summary>
    /// 工作流审批完成回调（由工作流系统调用）
    /// </summary>
    /// <remarks>
    /// 这是工作流完成后回写业务数据的标准流程：
    /// 1. 根据业务模块和业务ID查找业务数据
    /// 2. 更新业务数据状态和审批意见
    /// 3. 记录完成时间
    /// </remarks>
    [HttpPost("workflow/callback")]
    [AllowAnonymous] // 允许匿名访问，因为这是工作流系统内部调用
    [UnitOfWork]
    public async Task OnWorkflowCompleted([FromBody] WorkflowCallbackInput input)
    {
        // _logger.LogInformation("收到工作流回调请求 - InstanceCode: {InstanceCode}, BusinessModule: {BusinessModule}, BusinessId: {BusinessId}, Approved: {Approved}",
        //     input.InstanceCode, input.BusinessModule, input.BusinessId, input.Approved);

        // 1. 验证业务模块
        if (input.BusinessModule != BusinessModuleConst.Leave)
        {
            _logger.LogWarning("业务模块不匹配 - Expected: {Expected}, Actual: {Actual}",
                BusinessModuleConst.Leave, input.BusinessModule);
            return;
        }

        // 2. 获取请假单
        if (!input.BusinessId.HasValue)
        {
            _logger.LogWarning("业务ID为空");
            return;
        }

        var leave = await _leaveRep.GetByIdAsync(input.BusinessId.Value);
        if (leave == null)
        {
            _logger.LogWarning("请假单不存在 - BusinessId: {BusinessId}", input.BusinessId.Value);
            return;
        }

        _logger.LogInformation("找到请假单 - LeaveId: {LeaveId}, 当前状态: Status={Status}, WorkflowStatus={WorkflowStatus}",
            leave.Id, leave.Status, leave.WorkflowStatus);

        // 3. 更新业务数据状态
        if (input.Approved)
        {
            leave.Status = 2; // 2-已通过
            leave.WorkflowStatus = 2; // 2-已通过
        }
        else
        {
            leave.Status = 3; // 3-已拒绝
            leave.WorkflowStatus = 3; // 3-已拒绝
        }

        leave.WorkflowComment = input.Comment;
        leave.WorkflowCompleteTime = DateTime.Now;

        await _leaveRep.UpdateAsync(leave);

        _logger.LogInformation("工作流审批完成回调成功 - LeaveId: {LeaveId}, Approved: {Approved}, Comment: {Comment}, 更新后状态: Status={Status}, WorkflowStatus={WorkflowStatus}",
            leave.Id, input.Approved, input.Comment, leave.Status, leave.WorkflowStatus);
    }

    /// <summary>
    /// 分页查询请假单列表
    /// </summary>
    [HttpPost("page")]
    public async Task<SqlSugarPagedList<LeavePageOutput>> GetLeavePage([FromBody] LeavePageInput input)
    {
        var (userId, _, _, _) = WorkflowUserHelper.GetCurrentUser();

        var query = _leaveRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.LeaveType), l => l.LeaveType.Contains(input.LeaveType!))
            .WhereIF(input.WorkflowStatus.HasValue, l => l.WorkflowStatus == input.WorkflowStatus)
            .WhereIF(input.Status.HasValue, l => l.Status == input.Status)
            .Where(l => l.ApplicantId == userId) // 只查询当前用户的请假单
            .Select<LeavePageOutput>();

        return await query.OrderBuilder(input).ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 更新请假单
    /// </summary>
    [HttpPost("update")]
    [UnitOfWork]
    public async Task UpdateLeave([FromBody] UpdateLeaveInput input)
    {
        var leave = await _leaveRep.GetByIdAsync(input.Id)
            ?? throw Oops.Bah("请假单不存在");

        var (userId, _, _, _) = WorkflowUserHelper.GetCurrentUser();

        // 只能修改自己的草稿状态的请假单
        if (leave.ApplicantId != userId)
            throw Oops.Bah("只能修改自己的请假单");

        if (leave.Status != 0)
            throw Oops.Bah("只能修改草稿状态的请假单");

        leave.LeaveType = input.LeaveType;
        leave.StartTime = input.StartTime;
        leave.EndTime = input.EndTime;
        leave.Days = input.Days;
        leave.Reason = input.Reason;
        leave.Remark = input.Remark;

        await _leaveRep.UpdateAsync(leave);

        _logger.LogInformation("更新请假单成功 - LeaveId: {LeaveId}", leave.Id);
    }

    /// <summary>
    /// 删除请假单
    /// </summary>
    /// <remarks>
    /// 删除规则：
    /// 1. 只能删除自己的请假单
    /// 2. 草稿状态：直接删除
    /// 3. 审批中：先终止工作流实例，再删除
    /// 4. 已通过/已拒绝：直接删除（同时删除关联的工作流实例）
    /// </remarks>
    [HttpPost("delete")]
    public async Task DeleteLeave([FromBody] DeleteLeaveInput input)
    {
        var leave = await _leaveRep.GetByIdAsync(input.Id)
            ?? throw Oops.Bah("请假单不存在");

        var (userId, _, _, _) = WorkflowUserHelper.GetCurrentUser();

        // 只能删除自己的请假单
        if (leave.ApplicantId != userId)
            throw Oops.Bah("只能删除自己的请假单");

        // 如果正在审批中，需要先终止工作流实例
        if (leave.WorkflowStatus == 1 && !string.IsNullOrWhiteSpace(leave.WorkflowInstanceCodes))
        {
            var instanceCodes = leave.WorkflowInstanceCodes.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var instanceCode in instanceCodes)
            {
                try
                {
                    var instance = await _instanceRep.GetFirstAsync(i => i.InstanceCode == instanceCode);
                    if (instance != null && (instance.Status == (int)WorkflowStatusEnum.Running || instance.Status == (int)WorkflowStatusEnum.Suspended))
                    {
                        // 终止 WorkflowCore 实例
                        await _workflowCoreService.TerminateWorkflowAsync(instanceCode);

                        // 更新实例状态为已终止
                        instance.Status = (int)WorkflowStatusEnum.Terminated;
                        instance.CompleteTime = DateTime.Now;
                        var cancelRemark = "业务数据删除时自动终止";
                        instance.Remark = string.IsNullOrWhiteSpace(instance.Remark)
                            ? cancelRemark
                            : $"{instance.Remark}; {cancelRemark}";
                        await _instanceRep.UpdateAsync(instance);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "终止工作流实例失败，继续删除业务数据 - InstanceCode: {InstanceCode}", instanceCode);
                }
            }
        }

        // 删除关联的工作流实例（如果存在）
        if (!string.IsNullOrWhiteSpace(leave.WorkflowInstanceCodes))
        {
            var instanceCodes = leave.WorkflowInstanceCodes.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var instanceCode in instanceCodes)
            {
                try
                {
                    var instance = await _instanceRep.GetFirstAsync(i => i.InstanceCode == instanceCode);
                    if (instance != null)
                    {
                        // 删除工作流实例（会级联删除相关数据）
                        await _instanceRep.DeleteByIdAsync(instance.Id);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "删除工作流实例失败，继续删除业务数据 - InstanceCode: {InstanceCode}", instanceCode);
                }
            }
        }

        // 删除请假单
        await _leaveRep.DeleteByIdAsync(leave.Id);

        _logger.LogInformation("删除请假单成功 - LeaveId: {LeaveId}, Status: {Status}, WorkflowStatus: {WorkflowStatus}",
            leave.Id, leave.Status, leave.WorkflowStatus);
    }

    /// <summary>
    /// （测试用）修改请假单备注 - 供工作流任务节点 / 审批完成回调调用
    /// </summary>
    /// <remarks>
    /// 示例请求体：
    /// {
    ///   "id": 1,
    ///   "remark": "这是通过工作流回调修改的备注"
    /// }
    /// 可以在流程设计器任务节点或“审批完成回调”中配置该接口，用于验证 HTTP 回调是否生效。
    /// </remarks>
    [HttpPost("updateRemark")]
    [AllowAnonymous] // 供工作流内部调用，一般不携带登录 token
    [UnitOfWork]
    public async Task updateRemark([FromBody] UpdateLeaveRemarkInput input)
    {
        var leave = await _leaveRep.GetByIdAsync(input.Id)
            ?? throw Oops.Bah("请假单不存在");

        leave.Remark = input.Remark;
        await _leaveRep.UpdateAsync(leave);

        _logger.LogInformation("工作流内部接口修改请假备注成功 - LeaveId: {LeaveId}, Remark: {Remark}",
            leave.Id, leave.Remark);
    }

    /// <summary>
    /// 获取请假单详情（包含工作流信息）
    /// </summary>
    [HttpGet("detail")]
    public async Task<LeaveDetailOutput> GetLeaveDetail([FromQuery] long id)
    {
        var leave = await _leaveRep.GetByIdAsync(id)
            ?? throw Oops.Bah("请假单不存在");

        var output = new LeaveDetailOutput
        {
            Id = leave.Id,
            LeaveType = leave.LeaveType,
            StartTime = leave.StartTime,
            EndTime = leave.EndTime,
            Days = leave.Days,
            Reason = leave.Reason,
            ApplicantName = leave.ApplicantName,
            DeptName = leave.DeptName,
            Status = leave.Status,
            WorkflowStatus = leave.WorkflowStatus,
            WorkflowComment = leave.WorkflowComment,
            WorkflowCompleteTime = leave.WorkflowCompleteTime,
            Remark = leave.Remark
        };

        // 查询关联的工作流实例信息
        if (!string.IsNullOrWhiteSpace(leave.WorkflowInstanceCodes))
        {
            var instanceCodes = leave.WorkflowInstanceCodes.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (instanceCodes.Length > 0)
            {
                var instanceCode = instanceCodes[0]; // 取第一个实例
                var instance = await _instanceRep.GetFirstAsync(i => i.InstanceCode == instanceCode);
                if (instance != null)
                {
                    output.WorkflowInstanceCode = instance.InstanceCode;
                    output.WorkflowStatusText = GetWorkflowStatusText(instance.Status);
                }
            }
        }

        return output;
    }

    /// <summary>
    /// 根据业务ID获取业务数据（用于工作流发起时自动填充表单）
    /// </summary>
    /// <remarks>
    /// 这是工作流系统调用业务模块获取业务数据的标准接口
    /// 当从业务页面跳转到工作流发起页面时，工作流系统会调用此接口获取业务数据并自动填充表单
    /// </remarks>
    [HttpGet("getBusinessData")]
    public async Task<LeaveBusinessDataOutput> GetBusinessData([FromQuery] long businessId)
    {
        var leave = await _leaveRep.GetByIdAsync(businessId)
            ?? throw Oops.Bah("请假单不存在");

        // 返回用于工作流表单的数据格式
        return new LeaveBusinessDataOutput
        {
            BusinessId = leave.Id,
            LeaveType = leave.LeaveType,
            StartTime = leave.StartTime.ToString("yyyy-MM-dd HH:mm:ss"),
            EndTime = leave.EndTime.ToString("yyyy-MM-dd HH:mm:ss"),
            Days = leave.Days,
            Reason = leave.Reason,
            ApplicantName = leave.ApplicantName,
            DeptName = leave.DeptName,
            // 转换为JSON格式，用于工作流表单填充
            FormDataJson = JsonSerializer.Serialize(new
            {
                LeaveType = leave.LeaveType,
                StartTime = leave.StartTime.ToString("yyyy-MM-dd HH:mm:ss"),
                EndTime = leave.EndTime.ToString("yyyy-MM-dd HH:mm:ss"),
                Days = leave.Days,
                Reason = leave.Reason,
                ApplicantName = leave.ApplicantName,
                DeptName = leave.DeptName
            })
        };
    }

    /// <summary>
    /// 获取工作流状态文本
    /// </summary>
    private string GetWorkflowStatusText(int status)
    {
        return status switch
        {
            0 => "待执行",
            1 => "运行中",
            2 => "已完成",
            3 => "已终止",
            4 => "已暂停",
            _ => "未知"
        };
    }
}