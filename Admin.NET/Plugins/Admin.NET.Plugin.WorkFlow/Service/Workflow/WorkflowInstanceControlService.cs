// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流实例控制服务
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 32, Description = "工作流实例控制")]
[Route("api/workflow")]
public class WorkflowInstanceControlService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<WorkflowInstance> _instanceRep;
    private readonly SqlSugarRepository<WorkflowFlow> _flowRep;
    private readonly SqlSugarRepository<WorkflowTodo> _todoRep;
    private readonly SqlSugarRepository<WorkflowStepInstance> _stepInstanceRep;
    private readonly SqlSugarRepository<WorkflowExecutionLog> _logRep;
    private readonly IWorkflowCoreService _workflowCoreService;
    private readonly WorkflowNotificationService _notificationService;
    private readonly ILogger<WorkflowInstanceControlService> _logger;

    public WorkflowInstanceControlService(
        SqlSugarRepository<WorkflowInstance> instanceRep,
        SqlSugarRepository<WorkflowFlow> flowRep,
        SqlSugarRepository<WorkflowTodo> todoRep,
        SqlSugarRepository<WorkflowStepInstance> stepInstanceRep,
        SqlSugarRepository<WorkflowExecutionLog> logRep,
        IWorkflowCoreService workflowCoreService,
        WorkflowNotificationService notificationService,
        ILogger<WorkflowInstanceControlService> logger)
    {
        _instanceRep = instanceRep;
        _flowRep = flowRep;
        _todoRep = todoRep;
        _stepInstanceRep = stepInstanceRep;
        _logRep = logRep;
        _workflowCoreService = workflowCoreService;
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <summary>
    /// 取消流程
    /// </summary>
    [HttpPost("cancelWorkflow")]
    public async Task<WorkflowControlOutput> CancelWorkflow([FromBody] WorkflowControlInput input)
    {
        var (instance, operatorId, operatorName) = await ValidateAndGetInstanceAsync(
            input.InstanceCode,
            WorkflowStatusEnum.Running,
            "取消",
            requireStarter: true);

        // 终止 WorkflowCore 实例
        await TryExecuteWorkflowCoreActionAsync(
            () => _workflowCoreService.TerminateWorkflowAsync(input.InstanceCode),
            "终止", input.InstanceCode);

        // 更新实例状态
        instance.Status = (int)WorkflowStatusEnum.Terminated;
        instance.CompleteTime = DateTime.Now;
        AppendRemark(instance, "取消原因", input.Remark);
        await _instanceRep.UpdateAsync(instance);

        // 取消所有待处理的待办任务
        await CancelPendingTodosAsync(input.InstanceCode);

        // 更新所有执行中的步骤为已跳过
        await SkipRunningStepsAsync(input.InstanceCode);

        // 记录日志并发送通知
        await CreateLogAsync(instance, WorkflowActionTypeEnum.Cancel, operatorId, operatorName, "取消", input.Remark);
        await _notificationService.SendWorkflowEndNotificationAsync(instance, "取消", input.Remark);

        return BuildOutput(instance, "cancel", "流程已取消");
    }

    /// <summary>
    /// 暂停流程
    /// </summary>
    [HttpPost("pauseWorkflow")]
    public async Task<WorkflowControlOutput> PauseWorkflow([FromBody] WorkflowControlInput input)
    {
        var (instance, operatorId, operatorName) = await ValidateAndGetInstanceAsync(
            input.InstanceCode,
            WorkflowStatusEnum.Running,
            "暂停");

        // 暂停 WorkflowCore 实例
        await TryExecuteWorkflowCoreActionAsync(
            () => _workflowCoreService.SuspendWorkflowAsync(input.InstanceCode),
            "暂停", input.InstanceCode);

        // 更新实例状态
        instance.Status = (int)WorkflowStatusEnum.Suspended;
        AppendRemark(instance, "暂停原因", input.Remark);
        await _instanceRep.UpdateAsync(instance);

        // 记录日志
        await CreateLogAsync(instance, WorkflowActionTypeEnum.Pause, operatorId, operatorName, "暂停", input.Remark);

        return BuildOutput(instance, "pause", "流程已暂停");
    }

    /// <summary>
    /// 恢复流程
    /// </summary>
    [HttpPost("resumeWorkflow")]
    public async Task<WorkflowControlOutput> ResumeWorkflow([FromBody] WorkflowControlInput input)
    {
        var (instance, operatorId, operatorName) = await ValidateAndGetInstanceAsync(
            input.InstanceCode,
            WorkflowStatusEnum.Suspended,
            "恢复");

        // 恢复 WorkflowCore 实例
        await TryExecuteWorkflowCoreActionAsync(
            () => _workflowCoreService.ResumeWorkflowAsync(input.InstanceCode),
            "恢复", input.InstanceCode);

        // 更新实例状态
        instance.Status = (int)WorkflowStatusEnum.Running;
        AppendRemark(instance, "恢复说明", input.Remark);
        await _instanceRep.UpdateAsync(instance);

        // 记录日志
        await CreateLogAsync(instance, WorkflowActionTypeEnum.Resume, operatorId, operatorName, "恢复", input.Remark);

        return BuildOutput(instance, "resume", "流程已恢复");
    }

    #region 私有辅助方法

    /// <summary>
    /// 验证并获取实例
    /// </summary>
    private async Task<(WorkflowInstance Instance, long OperatorId, string OperatorName)> ValidateAndGetInstanceAsync(
        string? instanceCode,
        WorkflowStatusEnum requiredStatus,
        string actionName,
        bool requireStarter = false)
    {
        if (string.IsNullOrWhiteSpace(instanceCode))
            throw Oops.Bah("实例编码不能为空");

        var (operatorId, _, operatorName, _) = WorkflowUserHelper.GetCurrentUser();

        var instance = await _instanceRep.GetFirstAsync(i => i.InstanceCode == instanceCode)
            ?? throw Oops.Bah("工作流实例不存在");

        if (requireStarter && instance.StarterId != operatorId)
            throw Oops.Bah($"无权限{actionName}此流程，只有发起人可以{actionName}");

        if (instance.Status != (int)requiredStatus)
        {
            var currentStatus = GetStatusName(instance.Status);
            var requiredStatusName = GetStatusName((int)requiredStatus);
            throw Oops.Bah($"流程当前状态为 {currentStatus}，无法{actionName}，只有{requiredStatusName}的流程可以{actionName}");
        }

        return (instance, operatorId, operatorName);
    }

    /// <summary>
    /// 尝试执行 WorkflowCore 操作
    /// </summary>
    private async Task TryExecuteWorkflowCoreActionAsync(Func<Task> action, string actionName, string instanceCode)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{ActionName} WorkflowCore 实例失败 - InstanceCode: {InstanceCode}", actionName, instanceCode);
            throw;
        }
    }

    /// <summary>
    /// 取消待处理的待办任务
    /// </summary>
    private async Task CancelPendingTodosAsync(string instanceCode)
    {
        var todos = await _todoRep.GetListAsync(t => t.InstanceCode == instanceCode && t.Status == 0);
        if (todos?.Count > 0)
        {
            var now = DateTime.Now;
            todos.ForEach(t =>
            {
                t.Status = 2;
                t.HandleTime = now;
                t.HandleComment = "流程已取消";
            });
            await _todoRep.UpdateRangeAsync(todos);
        }
    }

    /// <summary>
    /// 跳过执行中的步骤
    /// </summary>
    private async Task SkipRunningStepsAsync(string instanceCode)
    {
        var runningSteps = await _stepInstanceRep.GetListAsync(s =>
            s.InstanceCode == instanceCode &&
            (s.Status == (int)WorkflowStepStatusEnum.Pending || s.Status == (int)WorkflowStepStatusEnum.Running));

        if (runningSteps?.Count > 0)
        {
            var now = DateTime.Now;
            runningSteps.ForEach(s =>
            {
                s.Status = (int)WorkflowStepStatusEnum.Skipped;
                s.CompleteTime = now;
            });
            await _stepInstanceRep.UpdateRangeAsync(runningSteps);
        }
    }

    /// <summary>
    /// 追加备注
    /// </summary>
    private static void AppendRemark(WorkflowInstance instance, string prefix, string? remark)
    {
        if (string.IsNullOrWhiteSpace(remark)) return;
        instance.Remark = string.IsNullOrWhiteSpace(instance.Remark)
            ? $"{prefix}：{remark}"
            : $"{instance.Remark}; {prefix}：{remark}";
    }

    /// <summary>
    /// 创建执行日志
    /// </summary>
    private async Task CreateLogAsync(
        WorkflowInstance instance,
        WorkflowActionTypeEnum actionType,
        long operatorId,
        string operatorName,
        string actionName,
        string? remark)
    {
        var flow = await _flowRep.GetByIdAsync(instance.FlowId);
        var content = $"{actionName}工作流：{flow?.Name ?? "未知流程"}";
        if (!string.IsNullOrWhiteSpace(remark))
            content += $"，{(actionName == "恢复" ? "说明" : "原因")}：{remark}";

        await _logRep.InsertAsync(new WorkflowExecutionLog
        {
            InstanceId = instance.Id,
            InstanceCode = instance.InstanceCode,
            FlowId = instance.FlowId,
            FlowCode = instance.FlowCode,
            DefinitionId = instance.DefinitionId,
            WorkflowCode = instance.WorkflowCode,
            ActionType = actionType.ToString().ToLower(),
            OperatorId = operatorId,
            OperatorName = operatorName,
            ActionContent = content,
            Result = "success"
        });
    }

    /// <summary>
    /// 构建输出结果
    /// </summary>
    private static WorkflowControlOutput BuildOutput(WorkflowInstance instance, string actionType, string message)
    {
        return new WorkflowControlOutput
        {
            Success = true,
            Message = message,
            InstanceCode = instance.InstanceCode,
            ActionType = actionType,
            Status = instance.Status
        };
    }

    /// <summary>
    /// 获取状态名称
    /// </summary>
    private static string GetStatusName(int status) => status switch
    {
        0 => "待执行",
        1 => "运行中",
        2 => "已完成",
        3 => "已终止",
        4 => "已暂停",
        _ => "未知状态"
    };

    #endregion 私有辅助方法
}