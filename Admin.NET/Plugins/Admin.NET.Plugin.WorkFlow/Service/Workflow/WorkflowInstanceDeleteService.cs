// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流实例删除服务
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 200, Description = "工作流实例删除服务")]
[Route("api/workflow")]
public class WorkflowInstanceDeleteService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<WorkflowInstance> _instanceRep;
    private readonly SqlSugarRepository<WorkflowStepInstance> _stepInstanceRep;
    private readonly SqlSugarRepository<WorkflowTodo> _todoRep;
    private readonly SqlSugarRepository<WorkflowExecutionLog> _logRep;
    private readonly SqlSugarRepository<WorkflowFormRecord> _formRecordRep;
    private readonly SqlSugarRepository<WorkflowFlowRecord> _flowRecordRep;
    private readonly SqlSugarRepository<WorkflowFlow> _flowRep;
    private readonly SqlSugarRepository<WorkflowDefinition> _definitionRep;
    private readonly IWorkflowCoreService _workflowCoreService;
    private readonly ILogger<WorkflowInstanceDeleteService> _logger;

    public WorkflowInstanceDeleteService(
        SqlSugarRepository<WorkflowInstance> instanceRep,
        SqlSugarRepository<WorkflowStepInstance> stepInstanceRep,
        SqlSugarRepository<WorkflowTodo> todoRep,
        SqlSugarRepository<WorkflowExecutionLog> logRep,
        SqlSugarRepository<WorkflowFormRecord> formRecordRep,
        SqlSugarRepository<WorkflowFlowRecord> flowRecordRep,
        SqlSugarRepository<WorkflowFlow> flowRep,
        SqlSugarRepository<WorkflowDefinition> definitionRep,
        IWorkflowCoreService workflowCoreService,
        ILogger<WorkflowInstanceDeleteService> logger)
    {
        _instanceRep = instanceRep;
        _stepInstanceRep = stepInstanceRep;
        _todoRep = todoRep;
        _logRep = logRep;
        _formRecordRep = formRecordRep;
        _flowRecordRep = flowRecordRep;
        _flowRep = flowRep;
        _definitionRep = definitionRep;
        _workflowCoreService = workflowCoreService;
        _logger = logger;
    }

    /// <summary>
    /// 删除工作流实例（仅限发起人删除）
    /// </summary>
    [HttpDelete("deleteInstance")]
    public async Task<DeleteWorkflowInstanceOutput> DeleteInstance([FromBody] DeleteWorkflowInstanceInput input)
    {
        if (string.IsNullOrWhiteSpace(input.InstanceCode))
            throw Oops.Bah("实例编码不能为空");

        // 获取当前用户并验证权限
        var (currentUserId, _, _, _) = WorkflowUserHelper.GetCurrentUser();
        var instance = await _instanceRep.GetFirstAsync(i => i.InstanceCode == input.InstanceCode)
            ?? throw Oops.Bah("工作流实例不存在");

        if (instance.StarterId != currentUserId)
            throw Oops.Bah("只有流程发起人可以删除该流程实例");

        // 如果流程正在运行或已暂停，先终止
        if (instance.Status == (int)WorkflowStatusEnum.Running || instance.Status == (int)WorkflowStatusEnum.Suspended)
        {
            await TerminateAndUpdateInstanceAsync(instance, input.Remark);
        }

        // 级联删除相关数据
        var deleteResult = await DeleteRelatedDataAsync(instance);

        // 删除流程实例
        await _instanceRep.DeleteByIdAsync(instance.Id);

        // 清理 WorkflowCore 持久化数据
        await CleanupWorkflowCoreDataAsync(instance);

        // 清理无用的 WorkflowFlow
        await CleanupOrphanFlowAsync(instance.FlowId);

        return new DeleteWorkflowInstanceOutput
        {
            Success = true,
            Message = "流程实例已删除",
            InstanceCode = instance.InstanceCode,
            DeletedTodos = deleteResult.Todos,
            DeletedLogs = deleteResult.Logs,
            DeletedSteps = deleteResult.Steps,
            DeletedFormRecords = deleteResult.FormRecords,
            DeletedFlowRecords = deleteResult.FlowRecords
        };
    }

    #region 私有辅助方法

    /// <summary>
    /// 终止并更新实例状态
    /// </summary>
    private async Task TerminateAndUpdateInstanceAsync(WorkflowInstance instance, string? remark)
    {
        try
        {
            await _workflowCoreService.TerminateWorkflowAsync(instance.InstanceCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[WorkflowInstanceDeleteService] 终止 WorkflowCore 实例失败，继续删除");
        }

        instance.Status = (int)WorkflowStatusEnum.Terminated;
        var cancelRemark = string.IsNullOrWhiteSpace(remark) ? "删除前自动取消" : $"删除前自动取消：{remark}";
        instance.Remark = string.IsNullOrWhiteSpace(instance.Remark) ? cancelRemark : $"{instance.Remark}; {cancelRemark}";
        await _instanceRep.UpdateAsync(instance);
    }

    /// <summary>
    /// 删除关联数据
    /// </summary>
    private async Task<(int Todos, int Logs, int Steps, int FormRecords, int FlowRecords)> DeleteRelatedDataAsync(WorkflowInstance instance)
    {
        var instanceId = instance.Id;

        var todos = await _todoRep.AsDeleteable().Where(t => t.InstanceId == instanceId).ExecuteCommandAsync();
        var logs = await _logRep.AsDeleteable().Where(l => l.InstanceId == instanceId).ExecuteCommandAsync();
        var steps = await _stepInstanceRep.AsDeleteable().Where(s => s.InstanceId == instanceId).ExecuteCommandAsync();
        var formRecords = await _formRecordRep.AsDeleteable().Where(f => f.InstanceId == instanceId).ExecuteCommandAsync();
        var flowRecords = await _flowRecordRep.AsDeleteable().Where(f => f.InstanceId == instanceId).ExecuteCommandAsync();

        return (todos, logs, steps, formRecords, flowRecords);
    }

    /// <summary>
    /// 清理 WorkflowCore 持久化数据
    /// </summary>
    private async Task CleanupWorkflowCoreDataAsync(WorkflowInstance instance)
    {
        try
        {
            var workflowRows = await GetWorkflowCoreRowsAsync(instance);
            if (workflowRows.Count == 0) return;

            // 按依赖顺序删除
            var workflowPersistenceIds = workflowRows.Select(u => u.PersistenceId).Distinct().ToList();
            var workflowInstanceIds = workflowRows.Select(u => u.InstanceId).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().ToList();
            var executionPointerIds = await _instanceRep.Context.Queryable<WorkflowCoreExecutionPointer>()
                .Where(u => workflowPersistenceIds.Contains(u.WorkflowId))
                .Select(u => u.PersistenceId)
                .ToListAsync();

            // Delete dependents first so every provider handles FK constraints consistently.
            if (executionPointerIds.Count > 0)
            {
                await _instanceRep.Context.Deleteable<WorkflowCoreExtensionAttribute>()
                    .Where(u => executionPointerIds.Contains(u.ExecutionPointerId))
                    .ExecuteCommandAsync();
            }

            await _instanceRep.Context.Deleteable<WorkflowCoreExecutionError>()
                .Where(u => workflowPersistenceIds.Contains(u.WorkflowId))
                .ExecuteCommandAsync();

            await _instanceRep.Context.Deleteable<WorkflowCoreExecutionPointer>()
                .Where(u => workflowPersistenceIds.Contains(u.WorkflowId))
                .ExecuteCommandAsync();

            if (workflowInstanceIds.Count > 0)
            {
                await _instanceRep.Context.Deleteable<WorkflowCoreSubscription>()
                    .Where(u => workflowInstanceIds.Contains(u.WorkflowId))
                    .ExecuteCommandAsync();
            }

            var eventKeyPrefix = WorkflowEventKeyHelper.Build(instance.InstanceCode, string.Empty);
            await _instanceRep.Context.Deleteable<WorkflowCoreEvent>()
                .Where(u => u.EventKey.StartsWith(eventKeyPrefix))
                .ExecuteCommandAsync();

            // 删除 workflow 主表
            var deleted = await _instanceRep.Context.Deleteable<WorkflowCoreWorkflow>()
                .Where(u => workflowPersistenceIds.Contains(u.PersistenceId))
                .ExecuteCommandAsync();

            if (deleted == 0)
            {
                _logger.LogDebug("[WorkflowInstanceDeleteService] workflow 表中未找到对应记录 - InstanceCode: {InstanceCode}", instance.InstanceCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[WorkflowInstanceDeleteService] 清理 WorkflowCore 持久化数据失败");
        }
    }

    private async Task<List<WorkflowCoreWorkflow>> GetWorkflowCoreRowsAsync(WorkflowInstance instance)
    {
        var query = _instanceRep.Context.Queryable<WorkflowCoreWorkflow>();

        if (!string.IsNullOrWhiteSpace(instance.WorkflowCoreInstanceId))
            return await query.Where(u => u.InstanceId == instance.WorkflowCoreInstanceId).ToListAsync();

        if (!string.IsNullOrWhiteSpace(instance.InstanceCode))
            return await query.Where(u => u.Reference == instance.InstanceCode || u.InstanceId == instance.InstanceCode).ToListAsync();

        return [];
    }

    /// <summary>
    /// 清理无用的 WorkflowFlow
    /// </summary>
    private async Task CleanupOrphanFlowAsync(long flowId)
    {
        var remainingCount = await _instanceRep.AsQueryable()
            .Where(i => i.FlowId == flowId && i.IsDelete == false)
            .CountAsync();

        if (remainingCount > 0) return;

        var hasDefinition = await _definitionRep.AsQueryable()
            .Where(d => d.FlowId == flowId && d.IsDelete == false)
            .AnyAsync();

        if (!hasDefinition)
        {
            await _flowRep.DeleteByIdAsync(flowId);
            _logger.LogDebug("[WorkflowInstanceDeleteService] 已删除无用的 WorkflowFlow - FlowId: {FlowId}", flowId);
        }
    }

    #endregion 私有辅助方法
}

/// <summary>
/// 删除工作流实例输入
/// </summary>
public class DeleteWorkflowInstanceInput
{
    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; } = string.Empty;

    /// <summary>
    /// 备注（可选）
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 删除工作流实例输出
/// </summary>
public class DeleteWorkflowInstanceOutput
{
    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 消息
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 实例编码
    /// </summary>
    public string InstanceCode { get; set; } = string.Empty;

    /// <summary>
    /// 删除的待办数量
    /// </summary>
    public int DeletedTodos { get; set; }

    /// <summary>
    /// 删除的日志数量
    /// </summary>
    public int DeletedLogs { get; set; }

    /// <summary>
    /// 删除的步骤数量
    /// </summary>
    public int DeletedSteps { get; set; }

    /// <summary>
    /// 删除的表单记录数量
    /// </summary>
    public int DeletedFormRecords { get; set; }

    /// <summary>
    /// 删除的流程记录数量
    /// </summary>
    public int DeletedFlowRecords { get; set; }
}