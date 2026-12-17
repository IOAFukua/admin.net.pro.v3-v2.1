// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流审批服务
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 41, Description = "工作流审批处理")]
[Route("api/workflow")]
public class WorkflowApprovalService : IDynamicApiController, ITransient
{
    private const string ActionApprove = "approve";
    private const string ActionReject = "reject";
    private const string ActionTransfer = "transfer";

    private readonly SqlSugarRepository<WorkflowTodo> _todoRep;
    private readonly SqlSugarRepository<WorkflowInstance> _instanceRep;
    private readonly SqlSugarRepository<WorkflowStepInstance> _stepInstanceRep;
    private readonly SqlSugarRepository<WorkflowExecutionLog> _logRep;
    private readonly SqlSugarRepository<WorkflowDefinition> _definitionRep;
    private readonly SqlSugarRepository<WorkflowFormRecord> _formRecordRep;
    private readonly IWorkflowCoreService _workflowCoreService;
    private readonly WorkflowNotificationService _notificationService;
    private readonly WorkflowRejectService _rejectService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<WorkflowApprovalService> _logger;
    private readonly WorkFlowOptions _workFlowOptions;

    public WorkflowApprovalService(
        SqlSugarRepository<WorkflowTodo> todoRep,
        SqlSugarRepository<WorkflowInstance> instanceRep,
        SqlSugarRepository<WorkflowStepInstance> stepInstanceRep,
        SqlSugarRepository<WorkflowExecutionLog> logRep,
        SqlSugarRepository<WorkflowDefinition> definitionRep,
        SqlSugarRepository<WorkflowFormRecord> formRecordRep,
        IWorkflowCoreService workflowCoreService,
        WorkflowNotificationService notificationService,
        WorkflowRejectService rejectService,
        IHttpClientFactory httpClientFactory,
        ILogger<WorkflowApprovalService> logger,
        IOptions<WorkFlowOptions> workFlowOptions)
    {
        _todoRep = todoRep;
        _instanceRep = instanceRep;
        _stepInstanceRep = stepInstanceRep;
        _logRep = logRep;
        _definitionRep = definitionRep;
        _formRecordRep = formRecordRep;
        _workflowCoreService = workflowCoreService;
        _notificationService = notificationService;
        _rejectService = rejectService;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _workFlowOptions = workFlowOptions.Value;
    }

    /// <summary>
    /// 审批工作流
    /// </summary>
    [HttpPost("approveWorkflow")]
    [UnitOfWork]
    public async Task<ApproveWorkflowOutput> ApproveWorkflow([FromBody] ApproveWorkflowInput input)
    {
        var (operatorId, _, operatorName, _) = WorkflowUserHelper.GetCurrentUser();
        var todo = await ValidateInputAndGetTodoAsync(input, operatorId);

        var instance = await _instanceRep.GetByIdAsync(todo.InstanceId)
            ?? throw Oops.Bah("工作流实例不存在");

        if (instance.Status != (int)WorkflowStatusEnum.Running)
            throw Oops.Bah("工作流实例非运行中，无法审批");

        var stepInstance = await _stepInstanceRep.GetByIdAsync(todo.StepInstanceId)
            ?? throw Oops.Bah("步骤实例不存在");

        var action = input.Action.ToLower();
        var now = DateTime.Now;

        // 更新待办任务状态
        await UpdateTodoStatusAsync(todo, action, input, now);

        // 更新步骤实例状态
        var shouldCompleteStep = await UpdateStepInstanceAsync(instance, stepInstance, todo, action, operatorId, operatorName, input.Comment, now);

        // 记录执行日志
        await CreateExecutionLogAsync(instance, stepInstance, todo, action, operatorId, operatorName, input);

        // 推进流程
        await TryAdvanceWorkflowAsync(instance, stepInstance, todo, action, shouldCompleteStep, operatorId, operatorName, input);

        return new ApproveWorkflowOutput
        {
            Success = true,
            Message = GetActionMessage(action),
            TodoId = todo.Id,
            InstanceCode = instance.InstanceCode,
            Action = action
        };
    }

    #region 输入验证

    private async Task<WorkflowTodo> ValidateInputAndGetTodoAsync(ApproveWorkflowInput input, long operatorId)
    {
        if (string.IsNullOrWhiteSpace(input.Action))
            throw Oops.Bah("操作类型不能为空");

        var action = input.Action.ToLower();
        if (action != ActionApprove && action != ActionReject && action != ActionTransfer)
            throw Oops.Bah("操作类型无效，只能是 approve/reject/transfer");

        if (action == ActionTransfer && (!input.NextApproverId.HasValue || input.NextApproverId.Value <= 0))
            throw Oops.Bah("转办操作必须指定目标用户ID");

        var todo = await FindTodoAsync(input, operatorId);

        if (todo.TodoUserId != operatorId)
            throw Oops.Bah("无权限处理此待办任务");

        // 防止并发审批：直接查询并检查状态
        // 由于SqlSugar不支持ForUpdate，我们使用条件更新来确保原子性
        var latestTodo = await _todoRep.AsQueryable()
            .Where(t => t.Id == todo.Id && t.Status == 0 && t.IsDelete == false)
            .FirstAsync();

        if (latestTodo == null)
        {
            // 如果查询不到，说明已被处理或不存在
            var currentTodo = await _todoRep.GetByIdAsync(todo.Id);
            if (currentTodo == null)
                throw Oops.Bah("待办任务不存在");

            var statusText = currentTodo.Status == 1 ? "已处理" : currentTodo.Status == 2 ? "已拒绝" : "状态异常";
            throw Oops.Bah($"该待办任务已被处理（状态：{statusText}），无法重复操作");
        }

        // 再次验证权限（防止数据被修改）
        if (latestTodo.TodoUserId != operatorId)
            throw Oops.Bah("无权限处理此待办任务");

        return latestTodo;
    }

    private async Task<WorkflowTodo> FindTodoAsync(ApproveWorkflowInput input, long operatorId)
    {
        if (input.TodoId.HasValue)
        {
            return await _todoRep.GetByIdAsync(input.TodoId.Value)
                ?? throw Oops.Bah("待办任务不存在");
        }

        if (!string.IsNullOrWhiteSpace(input.InstanceCode))
        {
            if (string.IsNullOrWhiteSpace(input.StepCode))
                throw Oops.Bah("使用实例编码查询时，必须提供步骤编码");

            return await _todoRep.GetFirstAsync(t =>
                t.InstanceCode == input.InstanceCode
                && t.StepCode == input.StepCode
                && t.TodoUserId == operatorId
                && t.Status == 0)
                ?? throw Oops.Bah("待办任务不存在或无权限");
        }

        throw Oops.Bah("请提供待办任务Id或实例编码+步骤编码");
    }

    #endregion 输入验证

    #region 待办任务处理

    private async Task UpdateTodoStatusAsync(WorkflowTodo todo, string action, ApproveWorkflowInput input, DateTime now)
    {
        // 使用条件更新确保原子性（乐观锁）
        // 只有当状态为0（待处理）时才更新，防止并发问题
        var newStatus = action == ActionReject ? 2 : 1;
        var updateCount = await _todoRep.AsUpdateable(new WorkflowTodo
        {
            Id = todo.Id,
            Status = newStatus,
            HandleTime = now,
            HandleComment = input.Comment,
            IsTransferred = action == ActionTransfer,
            UpdateTime = now
        })
        .Where(t => t.Id == todo.Id && t.Status == 0 && t.IsDelete == false) // 条件更新：只有状态为0才更新
        .UpdateColumns(t => new { t.Status, t.HandleTime, t.HandleComment, t.IsTransferred, t.UpdateTime })
        .ExecuteCommandAsync();

        if (updateCount == 0)
        {
            // 更新失败，说明状态已被其他线程修改
            var currentTodo = await _todoRep.GetByIdAsync(todo.Id);
            var statusText = currentTodo?.Status == 1 ? "已处理" : currentTodo?.Status == 2 ? "已拒绝" : "状态异常";
            throw Oops.Bah($"该待办任务已被处理（状态：{statusText}），无法重复操作");
        }

        // 更新todo对象的状态，供后续使用
        todo.Status = newStatus;
        todo.HandleTime = now;
        todo.HandleComment = input.Comment;
        todo.IsTransferred = action == ActionTransfer;

        if (action == ActionTransfer)
        {
            await CreateTransferTodoAsync(todo, input);
        }
    }

    private async Task CreateTransferTodoAsync(WorkflowTodo sourceTodo, ApproveWorkflowInput input)
    {
        var newTodo = new WorkflowTodo
        {
            InstanceId = sourceTodo.InstanceId,
            InstanceCode = sourceTodo.InstanceCode,
            WorkflowCode = sourceTodo.WorkflowCode,
            FlowCode = sourceTodo.FlowCode,
            StepInstanceId = sourceTodo.StepInstanceId,
            StepCode = sourceTodo.StepCode,
            ApprovalFlowRecordId = sourceTodo.ApprovalFlowRecordId,
            FormRecordId = sourceTodo.FormRecordId,
            Title = sourceTodo.Title,
            BusinessType = sourceTodo.BusinessType,
            BusinessId = sourceTodo.BusinessId,
            BusinessModule = sourceTodo.BusinessModule,
            BusinessData = sourceTodo.BusinessData,
            TodoType = sourceTodo.TodoType,
            TodoUserId = input.NextApproverId!.Value,
            TodoUserName = input.NextApproverName ?? "未知用户",
            StarterId = sourceTodo.StarterId,
            StarterName = sourceTodo.StarterName,
            Priority = sourceTodo.Priority,
            Status = 0,
            Deadline = sourceTodo.Deadline,
            ActionUrl = sourceTodo.ActionUrl
        };
        await _todoRep.InsertAsync(newTodo);

        var instance = await _instanceRep.GetByIdAsync(sourceTodo.InstanceId);
        var stepInstance = await _stepInstanceRep.GetByIdAsync(sourceTodo.StepInstanceId);
        if (instance != null && stepInstance != null)
        {
            await _notificationService.SendTodoCreatedNotificationsAsync(instance, stepInstance, [newTodo]);
        }
    }

    /// <summary>
    /// 取消同一步骤的其他待办任务
    /// </summary>
    private async Task CancelOtherPendingTodosAsync(long stepInstanceId, long excludeTodoId, DateTime now, string reason)
    {
        var otherPendingTodos = await _todoRep.GetListAsync(t =>
            t.StepInstanceId == stepInstanceId &&
            t.Id != excludeTodoId &&
            t.Status == 0 &&
            t.IsDelete == false);

        foreach (var pendingTodo in otherPendingTodos)
        {
            pendingTodo.Status = 1;
            pendingTodo.HandleTime = now;
            pendingTodo.HandleComment = reason;
            await _todoRep.UpdateAsync(pendingTodo);
        }
    }

    #endregion 待办任务处理

    #region 步骤实例处理

    private async Task<bool> UpdateStepInstanceAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        string action,
        long operatorId,
        string operatorName,
        string? comment,
        DateTime now)
    {
        bool shouldCompleteStep = false;

        switch (action)
        {
            case ActionApprove:
                shouldCompleteStep = await HandleApproveAsync(instance, stepInstance, todo, operatorId, operatorName, comment, now);
                break;

            case ActionReject:
                await HandleRejectAsync(stepInstance, todo, operatorId, comment, now);
                await ExecuteApprovalCallbackAsync(instance, stepInstance, todo, ActionReject, operatorId, operatorName, comment);
                break;

            case ActionTransfer:
                stepInstance.CurrentApproverId = todo.TodoUserId; // 保持原审批人，新待办已创建
                break;
        }

        await _stepInstanceRep.UpdateAsync(stepInstance);
        return shouldCompleteStep;
    }

    private async Task<bool> HandleApproveAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        long operatorId,
        string operatorName,
        string? comment,
        DateTime now)
    {
        var approvalMode = stepInstance.ApprovalMode?.ToLower() ?? "single";

        return approvalMode switch
        {
            "single" => await CompleteStep(instance, stepInstance, todo, operatorId, operatorName, comment, now),
            "or" => await HandleOrApprovalAsync(instance, stepInstance, todo, operatorId, operatorName, comment, now),
            "and" => await HandleAndApprovalAsync(instance, stepInstance, todo, operatorId, operatorName, comment, now),
            _ => await CompleteStep(instance, stepInstance, todo, operatorId, operatorName, comment, now)
        };
    }

    private async Task<bool> CompleteStep(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        long operatorId,
        string operatorName,
        string? comment,
        DateTime now)
    {
        stepInstance.Status = (int)WorkflowStepStatusEnum.Completed;
        stepInstance.CompleteTime = now;
        stepInstance.CurrentApproverId = operatorId;
        stepInstance.ApprovalComment = comment;

        // 检查并执行审批完成回调
        await ExecuteApprovalCallbackAsync(instance, stepInstance, todo, ActionApprove, operatorId, operatorName, comment);

        // 审批完成后，根据节点配置创建抄送待办（TodoType = cc）
        try
        {
            await CreateCcTodosForStepAsync(instance, stepInstance);
        }
        catch (Exception ex)
        {
            // 抄送失败不影响主流程，仅记录日志
            _logger.LogError(ex, "创建抄送待办失败 - InstanceCode: {InstanceCode}, StepCode: {StepCode}", instance.InstanceCode, stepInstance.StepCode);
        }

        return true;
    }

    /// <summary>
    /// 根据当前步骤对应节点的抄送配置创建抄送待办
    /// </summary>
    private async Task CreateCcTodosForStepAsync(WorkflowInstance instance, WorkflowStepInstance stepInstance)
    {
        // 获取流程定义
        var definition = await _definitionRep.GetFirstAsync(d => d.Id == instance.DefinitionId);
        if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
        {
            _logger.LogDebug("创建抄送待办：流程定义不存在或定义JSON为空 - InstanceCode: {InstanceCode}", instance.InstanceCode);
            return;
        }

        var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
        if (dslDefinition == null || dslDefinition.Nodes == null)
        {
            _logger.LogDebug("创建抄送待办：DSL定义解析失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
            return;
        }

        // 查找当前步骤对应的节点
        var currentNode = dslDefinition.Nodes.FirstOrDefault(n =>
            n.Id == stepInstance.StepCode || n.Code == stepInstance.StepCode);
        if (currentNode == null)
        {
            _logger.LogDebug("创建抄送待办：未找到对应的节点 - StepCode: {StepCode}", stepInstance.StepCode);
            return;
        }

        // 仅用户任务节点支持抄送
        if (currentNode.Type != WorkflowDslNodeType.UserTask)
        {
            return;
        }

        if (currentNode.Properties == null ||
            !currentNode.Properties.TryGetValue("ccType", out var ccTypeObj) ||
            ccTypeObj == null)
        {
            // 未配置抄送
            return;
        }

        var ccType = ccTypeObj.ToString();
        currentNode.Properties.TryGetValue("ccScope", out var ccScopeObj);
        var ccScope = ccScopeObj?.ToString();

        var todoService = App.GetRequiredService<IWorkflowTodoService>();
        await todoService.CreateCcTodosAsync(instance, stepInstance, ccType, ccScope);
    }

    private async Task<bool> HandleOrApprovalAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        long operatorId,
        string operatorName,
        string? comment,
        DateTime now)
    {
        // 获取当前批次的审批人ID列表（从stepInstance.ApproverIds获取）
        var currentBatchApproverIds = new HashSet<long>();
        if (!string.IsNullOrWhiteSpace(stepInstance.ApproverIds))
        {
            var approverIdList = stepInstance.ApproverIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(id => long.TryParse(id.Trim(), out var uid) ? uid : (long?)null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .ToList();
            currentBatchApproverIds = new HashSet<long>(approverIdList);
        }

        // 如果获取到了当前批次审批人，只取消当前批次的其他待办；否则取消所有待办（兼容旧逻辑）
        if (currentBatchApproverIds.Count > 0)
        {
            // 获取最新创建的待办时间，用于区分当前批次和历史批次
            var allTodos = await _todoRep.GetListAsync(t =>
                t.StepInstanceId == stepInstance.Id &&
                t.TodoType == "todo" &&
                t.IsDelete == false);

            var currentBatchTodos = allTodos.Where(t => currentBatchApproverIds.Contains(t.TodoUserId)).ToList();
            if (currentBatchTodos.Count > 0)
            {
                var latestCreateTime = currentBatchTodos.Max(t => t.CreateTime);

                // 只取消当前批次的其他待处理待办
                var otherPendingTodos = await _todoRep.GetListAsync(t =>
                    t.StepInstanceId == stepInstance.Id &&
                    t.Id != todo.Id &&
                    t.Status == 0 &&
                    currentBatchApproverIds.Contains(t.TodoUserId) &&
                    t.CreateTime >= latestCreateTime.AddSeconds(-5) &&
                    t.IsDelete == false);

                foreach (var pendingTodo in otherPendingTodos)
                {
                    pendingTodo.Status = 1;
                    pendingTodo.HandleTime = now;
                    pendingTodo.HandleComment = "因或签已通过而自动完成";
                    await _todoRep.UpdateAsync(pendingTodo);
                }
            }
            else
            {
                // 如果没有找到当前批次待办，使用旧逻辑
                await CancelOtherPendingTodosAsync(stepInstance.Id, todo.Id, now, "因或签已通过而自动完成");
            }
        }
        else
        {
            // 如果没有配置审批人ID，使用旧逻辑（兼容性处理）
            await CancelOtherPendingTodosAsync(stepInstance.Id, todo.Id, now, "因或签已通过而自动完成");
        }

        return await CompleteStep(instance, stepInstance, todo, operatorId, operatorName, comment, now);
    }

    private async Task<bool> HandleAndApprovalAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        long operatorId,
        string operatorName,
        string? comment,
        DateTime now)
    {
        // 查询所有未删除的待办（包括所有状态：0-待处理，1-已处理，2-已拒绝）
        var allTodos = await _todoRep.GetListAsync(t =>
            t.StepInstanceId == stepInstance.Id &&
            t.TodoType == "todo" &&
            t.IsDelete == false);

        // 获取当前批次的审批人ID列表（从stepInstance.ApproverIds获取，这是最新创建的待办对应的审批人）
        var currentBatchApproverIds = new HashSet<long>();
        if (!string.IsNullOrWhiteSpace(stepInstance.ApproverIds))
        {
            var approverIdList = stepInstance.ApproverIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(id => long.TryParse(id.Trim(), out var uid) ? uid : (long?)null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .ToList();
            currentBatchApproverIds = new HashSet<long>(approverIdList);
        }
        else
        {
            // 如果没有配置，使用所有待办的用户ID（作为兜底）
            var allApproverIds = allTodos.Select(t => t.TodoUserId).Distinct().ToList();
            currentBatchApproverIds = new HashSet<long>(allApproverIds);
        }

        // 获取最新创建的待办时间，用于区分当前批次和历史批次
        // 找到所有当前批次审批人的待办，取最新的创建时间作为批次时间
        var currentBatchTodos = allTodos.Where(t => currentBatchApproverIds.Contains(t.TodoUserId)).ToList();
        if (currentBatchTodos.Count == 0)
        {
            _logger.LogWarning("[WorkflowApproval] 会签模式检查 - StepInstanceId: {StepInstanceId}, 未找到当前批次的待办", stepInstance.Id);
            return false;
        }

        // 获取最新创建的待办时间（作为当前批次的标识）
        var latestCreateTime = currentBatchTodos.Max(t => t.CreateTime);

        // 只统计当前批次（最新创建时间）的待办，排除历史待办
        var actualCurrentBatchTodos = currentBatchTodos
            .Where(t => t.CreateTime >= latestCreateTime.AddSeconds(-5)) // 允许5秒的时间差，避免时间精度问题
            .ToList();

        // 如果当前操作是拒绝，则标记为拒绝
        if (todo.Status == 2)
        {
            stepInstance.Status = (int)WorkflowStepStatusEnum.Rejected;
            stepInstance.CompleteTime = now;
            stepInstance.ApprovalComment = $"会签被拒绝；{comment}";
            stepInstance.CurrentApproverId = operatorId;

            // 只取消当前批次的其他待处理待办（基于最新创建时间）
            var otherPendingTodos = await _todoRep.GetListAsync(t =>
                t.StepInstanceId == stepInstance.Id &&
                t.Id != todo.Id &&
                t.Status == 0 &&
                currentBatchApproverIds.Contains(t.TodoUserId) &&
                t.CreateTime >= latestCreateTime.AddSeconds(-5) &&
                t.IsDelete == false);

            foreach (var pendingTodo in otherPendingTodos)
            {
                pendingTodo.Status = 1;
                pendingTodo.HandleTime = now;
                pendingTodo.HandleComment = "因会签被拒绝而取消";
                await _todoRep.UpdateAsync(pendingTodo);
            }

            return false;
        }

        // 统计当前批次（最新创建）的待办状态
        var currentBatchRejectedCount = actualCurrentBatchTodos.Count(t => t.Status == 2);
        var currentBatchPendingCount = actualCurrentBatchTodos.Count(t => t.Status == 0);
        var currentBatchCompletedCount = actualCurrentBatchTodos.Count(t => t.Status == 1);

        // 如果当前批次中有拒绝的（且不是当前操作），则标记为拒绝
        if (currentBatchRejectedCount > 0)
        {
            stepInstance.Status = (int)WorkflowStepStatusEnum.Rejected;
            stepInstance.CompleteTime = now;
            stepInstance.ApprovalComment = $"会签被拒绝；{comment}";
            stepInstance.CurrentApproverId = operatorId;

            // 只取消当前批次的其他待处理待办
            var otherPendingTodos = await _todoRep.GetListAsync(t =>
                t.StepInstanceId == stepInstance.Id &&
                t.Id != todo.Id &&
                t.Status == 0 &&
                currentBatchApproverIds.Contains(t.TodoUserId) &&
                t.CreateTime >= latestCreateTime.AddSeconds(-5) &&
                t.IsDelete == false);

            foreach (var pendingTodo in otherPendingTodos)
            {
                pendingTodo.Status = 1;
                pendingTodo.HandleTime = now;
                pendingTodo.HandleComment = "因会签被拒绝而取消";
                await _todoRep.UpdateAsync(pendingTodo);
            }

            return false;
        }

        // 会签模式：只有当当前批次的所有待办都处理完成（没有待处理的，且至少有一个已处理的），才完成步骤
        if (currentBatchPendingCount == 0 && currentBatchCompletedCount > 0)
        {
            // 验证所有当前批次的审批人都已处理（每个用户至少有一个已处理的待办）
            var allCurrentBatchUsersProcessed = currentBatchApproverIds.All(userId =>
            {
                var userTodos = actualCurrentBatchTodos.Where(t => t.TodoUserId == userId).ToList();
                return userTodos.Any(t => t.Status == 1); // 至少有一个已处理的
            });

            if (allCurrentBatchUsersProcessed)
            {
                stepInstance.Status = (int)WorkflowStepStatusEnum.Completed;
                stepInstance.CompleteTime = now;
                stepInstance.CurrentApproverId = operatorId;
                stepInstance.ApprovalComment = AppendComment(stepInstance.ApprovalComment, operatorName, comment);

                // 检查并执行审批完成回调
                await ExecuteApprovalCallbackAsync(instance, stepInstance, todo, ActionApprove, operatorId, operatorName, comment);

                return true;
            }
        }

        // 还有待处理的待办，继续等待（不会取消其他待办）
        stepInstance.ApprovalComment = AppendComment(stepInstance.ApprovalComment, operatorName, comment);
        stepInstance.CurrentApproverId = operatorId;
        return false;
    }

    private async Task HandleRejectAsync(
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        long operatorId,
        string? comment,
        DateTime now)
    {
        stepInstance.Status = (int)WorkflowStepStatusEnum.Rejected;
        stepInstance.CompleteTime = now;
        stepInstance.ApprovalComment = comment;
        stepInstance.CurrentApproverId = operatorId;
        await CancelOtherPendingTodosAsync(stepInstance.Id, todo.Id, now, "因审批被拒绝而自动取消");
    }

    private static string AppendComment(string? existingComment, string operatorName, string? newComment)
    {
        var formatted = $"[{operatorName}]: {newComment}";
        return string.IsNullOrWhiteSpace(existingComment) ? formatted : $"{existingComment}\n{formatted}";
    }

    #endregion 步骤实例处理

    #region 流程推进

    private async Task TryAdvanceWorkflowAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        string action,
        bool shouldCompleteStep,
        long operatorId,
        string operatorName,
        ApproveWorkflowInput input)
    {
        try
        {
            if (action == ActionApprove && shouldCompleteStep)
            {
                await AdvanceWorkflowForApproveAsync(instance, stepInstance, todo, operatorId, operatorName);
            }
            else if (action == ActionReject)
            {
                await HandleRejectWorkflowAsync(instance, stepInstance, todo, operatorId, operatorName, input.Comment);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "推进工作流流程失败 - InstanceCode: {InstanceCode}, StepCode: {StepCode}, Action: {Action}",
                instance.InstanceCode, stepInstance.StepCode, action);
            await LogErrorAsync(instance, stepInstance, operatorId, operatorName, ex);
            throw;
        }
    }

    private async Task AdvanceWorkflowForApproveAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        long operatorId,
        string operatorName)
    {
        var latestInstance = await _instanceRep.GetByIdAsync(instance.Id);
        if (latestInstance == null || latestInstance.Status != (int)WorkflowStatusEnum.Running)
            return;

        var definition = await _definitionRep.GetFirstAsync(d => d.Id == instance.DefinitionId);
        if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
            return;

        var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
        if (dslDefinition == null)
            return;

        var allStepInstances = await _stepInstanceRep.GetListAsync(s => s.InstanceId == instance.Id && s.IsDelete == false);
        var nextNodeCode = await FindNextNodeCodeAsync(dslDefinition, stepInstance, allStepInstances, latestInstance, operatorId, operatorName);

        if (!string.IsNullOrWhiteSpace(nextNodeCode))
        {
            await CreateOrUpdateNextStepAsync(latestInstance, nextNodeCode, allStepInstances, todo);
        }
    }

    private async Task<string?> FindNextNodeCodeAsync(
        WorkflowCoreDslDefinition dslDefinition,
        WorkflowStepInstance stepInstance,
        List<WorkflowStepInstance> allStepInstances,
        WorkflowInstance instance,
        long operatorId,
        string operatorName)
    {
        var currentNode = dslDefinition.Nodes.FirstOrDefault(n =>
            n.Id == stepInstance.StepCode || n.Code == stepInstance.StepCode);
        if (currentNode == null)
            return null;

        var outgoingEdge = dslDefinition.Edges?.FirstOrDefault(e => e.SourceNodeId == currentNode.Id);
        if (outgoingEdge == null)
        {
            await TryCompleteWorkflowIfNoMoreStepsAsync(instance, stepInstance, allStepInstances, operatorId, operatorName);
            return null;
        }

        var nextNode = dslDefinition.Nodes.FirstOrDefault(n => n.Id == outgoingEdge.TargetNodeId);
        if (nextNode == null)
            return null;

        return nextNode.Type switch
        {
            WorkflowDslNodeType.End => await HandleEndNodeAsync(instance, operatorId, operatorName),
            WorkflowDslNodeType.UserTask => nextNode.Code ?? nextNode.Id,
            WorkflowDslNodeType.Gateway => await HandleGatewayNodeAsync(dslDefinition, nextNode, allStepInstances, instance, operatorId, operatorName),
            _ => null
        };
    }

    private async Task<string?> HandleEndNodeAsync(WorkflowInstance instance, long operatorId, string operatorName)
    {
        await CompleteWorkflowAsync(instance, operatorId, operatorName, "最后一个节点审批完成，工作流已完成");
        return null;
    }

    private async Task<string?> HandleGatewayNodeAsync(
        WorkflowCoreDslDefinition dslDefinition,
        WorkflowDslNode gatewayNode,
        List<WorkflowStepInstance> allStepInstances,
        WorkflowInstance instance,
        long operatorId,
        string operatorName)
    {
        var gatewayInEdges = dslDefinition.Edges?.Where(e => e.TargetNodeId == gatewayNode.Id).ToList();
        if (gatewayInEdges == null || gatewayInEdges.Count <= 1)
            return await GetNodeAfterGatewayAsync(dslDefinition, gatewayNode, instance, operatorId, operatorName);

        _logger.LogInformation("[WorkflowApproval] 汇聚网关检查 - GatewayId: {GatewayId}, 入边数: {InEdgeCount}", gatewayNode.Id, gatewayInEdges.Count);

        // 检查所有入边分支是否都已完成
        // 策略：检查从每个入边源节点到汇聚节点之间的路径是否完成
        // 注意：对于条件网关的分支，只需要检查实际执行的分支（有步骤实例的分支）
        // 对于并行网关的分支，所有分支都必须执行并完成
        var visited = new HashSet<string>();
        var allBranchesCompleted = true;

        foreach (var inEdge in gatewayInEdges)
        {
            var sourceNode = dslDefinition.Nodes?.FirstOrDefault(n => n.Id == inEdge.SourceNodeId);
            if (sourceNode == null)
            {
                _logger.LogWarning("[WorkflowApproval] 汇聚网关入边的源节点不存在 - GatewayId: {GatewayId}, SourceNodeId: {SourceNodeId}",
                    gatewayNode.Id, inEdge.SourceNodeId);
                continue;
            }

            var sourceCode = sourceNode.Code ?? sourceNode.Id;
            _logger.LogInformation("[WorkflowApproval] 检查入边 - SourceNodeId: {SourceNodeId}, SourceCode: {SourceCode}, Type: {Type}",
                inEdge.SourceNodeId, sourceCode, sourceNode.Type);

            // 检查从源节点到汇聚节点之间的路径是否完成
            // 如果源节点是并行网关的分叉节点，需要检查它的所有出边分支是否都完成了
            var branchCompleted = CheckBranchPathCompleted(dslDefinition, inEdge.SourceNodeId, gatewayNode.Id, allStepInstances, new HashSet<string>(visited));

            if (!branchCompleted)
            {
                // 如果分支未完成，检查是否是因为分支未执行（条件网关未选择的分支）
                // 对于条件网关的分支，如果源节点是用户任务且没有步骤实例，说明分支未执行，应该跳过
                if (sourceNode.Type == WorkflowDslNodeType.UserTask)
                {
                    var stepInstance = allStepInstances.FirstOrDefault(s => s.StepCode == sourceCode);
                    if (stepInstance == null)
                    {
                        // 没有步骤实例，检查这个节点是否来自条件网关
                        // 查找指向该源节点的边，看是否有条件表达式
                        var incomingEdge = dslDefinition.Edges?.FirstOrDefault(e => e.TargetNodeId == sourceNode.Id);
                        if (incomingEdge != null && !string.IsNullOrWhiteSpace(incomingEdge.ConditionExpression))
                        {
                            // 这是条件网关的分支，没有实例说明分支未执行，应该跳过
                            _logger.LogInformation("[WorkflowApproval] 汇聚网关入边跳过（条件网关未执行的分支）- GatewayId: {GatewayId}, SourceNodeId: {SourceNodeId}, SourceCode: {SourceCode}, Condition: {Condition}",
                                gatewayNode.Id, inEdge.SourceNodeId, sourceCode, incomingEdge.ConditionExpression);
                            continue;
                        }

                        // 检查源节点的前驱节点是否是条件网关
                        var predecessorEdge = dslDefinition.Edges?.FirstOrDefault(e => e.TargetNodeId == sourceNode.Id);
                        if (predecessorEdge != null)
                        {
                            var predecessorNode = dslDefinition.Nodes?.FirstOrDefault(n => n.Id == predecessorEdge.SourceNodeId);
                            if (predecessorNode?.Type == WorkflowDslNodeType.Gateway)
                            {
                                var predecessorOutEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == predecessorNode.Id).ToList();
                                var hasCondition = predecessorOutEdges?.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)) ?? false;
                                if (hasCondition && !string.IsNullOrWhiteSpace(predecessorEdge.ConditionExpression))
                                {
                                    // 这是条件网关的分支，没有实例说明分支未执行，应该跳过
                                    _logger.LogInformation("[WorkflowApproval] 汇聚网关入边跳过（条件网关未执行的分支）- GatewayId: {GatewayId}, SourceNodeId: {SourceNodeId}, SourceCode: {SourceCode}",
                                        gatewayNode.Id, inEdge.SourceNodeId, sourceCode);
                                    continue;
                                }
                            }
                        }
                    }
                }

                _logger.LogInformation("[WorkflowApproval] 汇聚网关等待中，分支未完成 - GatewayId: {GatewayId}, SourceNodeId: {SourceNodeId}, SourceCode: {SourceCode}",
                    gatewayNode.Id, inEdge.SourceNodeId, sourceCode);
                allBranchesCompleted = false;
                // 不立即break，继续检查其他分支，以便记录所有未完成的分支
            }
        }

        if (!allBranchesCompleted)
        {
            return null;
        }

        _logger.LogInformation("[WorkflowApproval] 汇聚网关所有分支已完成，继续流转 - GatewayId: {GatewayId}", gatewayNode.Id);
        var nextNodeCode = await GetNodeAfterGatewayAsync(dslDefinition, gatewayNode, instance, operatorId, operatorName);
        _logger.LogInformation("[WorkflowApproval] 汇聚网关后节点 - GatewayId: {GatewayId}, NextNodeCode: {NextNodeCode}",
            gatewayNode.Id, nextNodeCode ?? "(空)");
        return nextNodeCode;
    }

    /// <summary>
    /// 检查网关的入边分支是否已完成（支持嵌套网关递归检查）
    /// </summary>
    private bool CheckGatewayBranchCompleted(
        WorkflowCoreDslDefinition dslDefinition,
        WorkflowDslNode gatewayNode,
        List<WorkflowStepInstance> allStepInstances)
    {
        if (dslDefinition.Edges == null || dslDefinition.Nodes == null)
            return true;

        var outEdges = dslDefinition.Edges.Where(e => e.SourceNodeId == gatewayNode.Id).ToList();
        var hasCondition = outEdges.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression));
        var inEdges = dslDefinition.Edges.Where(e => e.TargetNodeId == gatewayNode.Id).ToList();

        _logger.LogInformation("[WorkflowApproval] 子网关检查 - GatewayId: {GatewayId}, 是条件网关: {IsCondition}, 入边数: {InEdgeCount}",
            gatewayNode.Id, hasCondition, inEdges.Count);

        if (hasCondition)
        {
            // 条件网关：只需要有一个已执行的入边分支完成即可
            // 使用递归检查，支持嵌套网关
            var visited = new HashSet<string>();
            foreach (var inEdge in inEdges)
            {
                if (CheckBranchCompleted(dslDefinition, inEdge.SourceNodeId, allStepInstances, visited))
                {
                    _logger.LogInformation("[WorkflowApproval] 条件网关有分支已完成 - SourceNodeId: {SourceNodeId}", inEdge.SourceNodeId);
                    return true;
                }
            }
            _logger.LogInformation("[WorkflowApproval] 条件网关无已完成分支");
            return false;
        }
        else
        {
            // 并行网关：所有已执行的入边分支都必须完成
            // 使用递归检查，支持嵌套网关
            var visited = new HashSet<string>();
            var allCompleted = true;

            foreach (var inEdge in inEdges)
            {
                // 检查这个入边分支是否已完成（递归检查嵌套网关）
                var branchCompleted = CheckBranchCompleted(dslDefinition, inEdge.SourceNodeId, allStepInstances, new HashSet<string>(visited));

                if (!branchCompleted)
                {
                    _logger.LogInformation("[WorkflowApproval] 并行网关有分支未完成 - SourceNodeId: {SourceNodeId}", inEdge.SourceNodeId);
                    allCompleted = false;
                    break;
                }
            }

            if (allCompleted)
            {
                _logger.LogInformation("[WorkflowApproval] 并行网关所有分支已完成 - GatewayId: {GatewayId}", gatewayNode.Id);
            }

            return allCompleted;
        }
    }

    /// <summary>
    /// 检查从源节点到目标汇聚节点之间的路径是否已完成
    /// </summary>
    private bool CheckBranchPathCompleted(
        WorkflowCoreDslDefinition dslDefinition,
        string sourceNodeId,
        string targetGatewayId,
        List<WorkflowStepInstance> allStepInstances,
        HashSet<string> visited)
    {
        if (visited.Contains(sourceNodeId) || dslDefinition.Nodes == null || dslDefinition.Edges == null)
            return true;

        visited.Add(sourceNodeId);

        var node = dslDefinition.Nodes.FirstOrDefault(n => n.Id == sourceNodeId);
        if (node == null)
        {
            _logger.LogWarning("[WorkflowApproval] 节点不存在 - NodeId: {NodeId}", sourceNodeId);
            return true;
        }

        var nodeCode = node.Code ?? node.Id;
        _logger.LogInformation("[WorkflowApproval] 检查路径节点 - NodeId: {NodeId}, NodeCode: {NodeCode}, Type: {Type}, TargetGateway: {TargetGateway}",
            sourceNodeId, nodeCode, node.Type, targetGatewayId);

        // 如果已经到达目标汇聚节点，返回true
        if (sourceNodeId == targetGatewayId)
        {
            _logger.LogInformation("[WorkflowApproval] 已到达目标汇聚节点 - NodeId: {NodeId}", sourceNodeId);
            return true;
        }

        // 如果是用户任务节点，检查是否已完成
        if (node.Type == WorkflowDslNodeType.UserTask)
        {
            var stepInstance = allStepInstances.FirstOrDefault(s => s.StepCode == nodeCode);
            if (stepInstance == null)
            {
                // 没有步骤实例，检查这个节点是否来自条件网关的分支
                // 如果是条件网关的分支，没有实例说明分支未执行，应该视为已跳过
                var incomingEdge = dslDefinition.Edges?.FirstOrDefault(e => e.TargetNodeId == sourceNodeId);
                if (incomingEdge != null && !string.IsNullOrWhiteSpace(incomingEdge.ConditionExpression))
                {
                    // 这是条件网关的分支，没有实例说明分支未执行，视为已跳过
                    _logger.LogInformation("[WorkflowApproval] 用户任务节点无实例（条件网关未执行的分支，跳过）- NodeCode: {NodeCode}, Condition: {Condition}",
                        nodeCode, incomingEdge.ConditionExpression);
                    // 条件网关的分支未执行，视为已跳过，但需要检查后续节点是否能到达汇聚节点
                    // 对于条件网关未执行的分支，后续节点也应该未执行，所以直接返回true（视为已跳过）
                    return true;
                }

                // 不是条件网关的分支，没有实例说明未执行，返回false
                _logger.LogInformation("[WorkflowApproval] 用户任务节点无实例（分支未执行）- NodeCode: {NodeCode}", nodeCode);
                return false; // 并行网关的分支必须执行，如果没有实例说明未执行
            }
            var isCompleted = stepInstance.Status == (int)WorkflowStepStatusEnum.Completed;
            _logger.LogInformation("[WorkflowApproval] 用户任务节点检查 - NodeCode: {NodeCode}, Status: {Status}, IsCompleted: {IsCompleted}",
                nodeCode, stepInstance.Status, isCompleted);

            if (!isCompleted)
                return false;

            // 用户任务已完成，继续检查后续节点
            var outEdges = dslDefinition.Edges.Where(e => e.SourceNodeId == sourceNodeId).ToList();
            if (outEdges.Count == 0)
                return false; // 没有出边，无法到达汇聚节点

            // 检查所有出边路径是否都能到达汇聚节点（通常只有一个出边）
            return outEdges.All(e => CheckBranchPathCompleted(dslDefinition, e.TargetNodeId, targetGatewayId, allStepInstances, new HashSet<string>(visited)));
        }

        // 如果是开始节点，认为已完成，继续检查后续节点
        if (node.Type == WorkflowDslNodeType.Start)
        {
            var outEdges = dslDefinition.Edges.Where(e => e.SourceNodeId == sourceNodeId).ToList();
            if (outEdges.Count == 0)
                return false;
            return outEdges.All(e => CheckBranchPathCompleted(dslDefinition, e.TargetNodeId, targetGatewayId, allStepInstances, new HashSet<string>(visited)));
        }

        // 如果是网关节点
        if (node.Type == WorkflowDslNodeType.Gateway)
        {
            var outEdges = dslDefinition.Edges.Where(e => e.SourceNodeId == sourceNodeId).ToList();
            var hasCondition = outEdges.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression));
            var inEdges = dslDefinition.Edges.Where(e => e.TargetNodeId == sourceNodeId).ToList();

            _logger.LogInformation("[WorkflowApproval] 网关节点路径检查 - NodeId: {NodeId}, 是条件网关: {IsCondition}, 入边数: {InCount}, 出边数: {OutCount}",
                sourceNodeId, hasCondition, inEdges.Count, outEdges.Count);

            // 如果是汇聚节点（多个入边），检查所有入边分支是否都已完成
            if (inEdges.Count > 1)
            {
                var allInBranchesCompleted = inEdges.All(e =>
                    CheckBranchPathCompleted(dslDefinition, e.SourceNodeId, sourceNodeId, allStepInstances, new HashSet<string>(visited)));

                if (!allInBranchesCompleted)
                {
                    _logger.LogInformation("[WorkflowApproval] 汇聚节点等待中 - NodeId: {NodeId}", sourceNodeId);
                    return false;
                }

                // 所有入边分支都已完成，继续检查后续节点
                if (outEdges.Count == 0)
                    return sourceNodeId == targetGatewayId; // 如果没有出边，检查是否是目标汇聚节点

                return outEdges.All(e => CheckBranchPathCompleted(dslDefinition, e.TargetNodeId, targetGatewayId, allStepInstances, new HashSet<string>(visited)));
            }

            // 如果是分叉节点（多个出边，无条件），检查所有出边分支是否都已完成
            if (outEdges.Count > 1 && !hasCondition)
            {
                // 并行网关分叉：所有出边分支都必须完成，并且都能到达目标汇聚节点
                var allOutBranchesCompleted = outEdges.All(e =>
                    CheckBranchPathCompleted(dslDefinition, e.TargetNodeId, targetGatewayId, allStepInstances, new HashSet<string>(visited)));

                _logger.LogInformation("[WorkflowApproval] 并行网关分叉结果 - NodeId: {NodeId}, Result: {Result}", sourceNodeId, allOutBranchesCompleted);
                return allOutBranchesCompleted;
            }

            // 条件网关或单出边网关，检查出边路径
            if (outEdges.Count > 0)
            {
                if (hasCondition)
                {
                    // 条件网关：只需要有一个出边分支完成即可
                    return outEdges.Any(e =>
                        CheckBranchPathCompleted(dslDefinition, e.TargetNodeId, targetGatewayId, allStepInstances, new HashSet<string>(visited)));
                }
                else
                {
                    // 单出边，继续检查
                    return outEdges.All(e =>
                        CheckBranchPathCompleted(dslDefinition, e.TargetNodeId, targetGatewayId, allStepInstances, new HashSet<string>(visited)));
                }
            }

            // 没有出边，检查是否是目标汇聚节点
            return sourceNodeId == targetGatewayId;
        }

        // 其他节点类型，检查出边路径
        var nodeOutEdges = dslDefinition.Edges.Where(e => e.SourceNodeId == sourceNodeId).ToList();
        if (nodeOutEdges.Count == 0)
            return sourceNodeId == targetGatewayId; // 没有出边，检查是否是目标汇聚节点

        return nodeOutEdges.All(e => CheckBranchPathCompleted(dslDefinition, e.TargetNodeId, targetGatewayId, allStepInstances, new HashSet<string>(visited)));
    }

    /// <summary>
    /// 递归检查分支是否已完成（保留用于其他场景）
    /// </summary>
    private bool CheckBranchCompleted(
        WorkflowCoreDslDefinition dslDefinition,
        string nodeId,
        List<WorkflowStepInstance> allStepInstances,
        HashSet<string> visited)
    {
        if (visited.Contains(nodeId) || dslDefinition.Nodes == null || dslDefinition.Edges == null)
            return true;

        visited.Add(nodeId);

        var node = dslDefinition.Nodes.FirstOrDefault(n => n.Id == nodeId);
        if (node == null)
        {
            _logger.LogWarning("[WorkflowApproval] 节点不存在 - NodeId: {NodeId}", nodeId);
            return true;
        }

        var nodeCode = node.Code ?? node.Id;
        _logger.LogInformation("[WorkflowApproval] 检查节点 - NodeId: {NodeId}, NodeCode: {NodeCode}, Type: {Type}", nodeId, nodeCode, node.Type);

        // 如果是用户任务节点，检查是否已完成
        if (node.Type == WorkflowDslNodeType.UserTask)
        {
            var stepInstance = allStepInstances.FirstOrDefault(s => s.StepCode == nodeCode);
            if (stepInstance == null)
            {
                _logger.LogInformation("[WorkflowApproval] 用户任务节点无实例（分支未执行）- NodeCode: {NodeCode}", nodeCode);
                return true; // 默认返回 true，表示这个分支不需要检查（可能是条件网关未执行的分支）
            }
            var isCompleted = stepInstance.Status == (int)WorkflowStepStatusEnum.Completed;
            _logger.LogInformation("[WorkflowApproval] 用户任务节点检查 - NodeCode: {NodeCode}, Status: {Status}, IsCompleted: {IsCompleted}",
                nodeCode, stepInstance.Status, isCompleted);
            return isCompleted;
        }

        // 如果是开始节点，认为已完成
        if (node.Type == WorkflowDslNodeType.Start)
            return true;

        // 如果是网关节点，检查其出边是否有条件（区分并行网关和条件网关）
        if (node.Type == WorkflowDslNodeType.Gateway)
        {
            var outEdges = dslDefinition.Edges.Where(e => e.SourceNodeId == nodeId).ToList();
            var hasCondition = outEdges.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression));
            var inEdges = dslDefinition.Edges.Where(e => e.TargetNodeId == nodeId).ToList();

            _logger.LogInformation("[WorkflowApproval] 网关节点检查 - NodeId: {NodeId}, 是条件网关: {IsCondition}, 入边数: {InCount}, 出边数: {OutCount}",
                nodeId, hasCondition, inEdges.Count, outEdges.Count);

            if (hasCondition)
            {
                // 条件网关：只需要有一个入边分支完成即可（因为条件网关只走一条路）
                var result = inEdges.Any(e => CheckBranchCompleted(dslDefinition, e.SourceNodeId, allStepInstances, new HashSet<string>(visited)));
                _logger.LogInformation("[WorkflowApproval] 条件网关结果 - NodeId: {NodeId}, Result: {Result}", nodeId, result);
                return result;
            }
            else
            {
                // 并行网关：所有入边分支都必须完成
                var result = inEdges.All(e => CheckBranchCompleted(dslDefinition, e.SourceNodeId, allStepInstances, new HashSet<string>(visited)));
                _logger.LogInformation("[WorkflowApproval] 并行网关结果 - NodeId: {NodeId}, Result: {Result}", nodeId, result);
                return result;
            }
        }

        // 其他节点类型，检查入边
        var nodeInEdges = dslDefinition.Edges.Where(e => e.TargetNodeId == nodeId).ToList();
        return nodeInEdges.All(e => CheckBranchCompleted(dslDefinition, e.SourceNodeId, allStepInstances, visited));
    }

    private async Task<string?> GetNodeAfterGatewayAsync(
        WorkflowCoreDslDefinition dslDefinition,
        WorkflowDslNode gatewayNode,
        WorkflowInstance instance,
        long operatorId,
        string operatorName)
    {
        var gatewayOutEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == gatewayNode.Id).ToList();
        if (gatewayOutEdges == null || gatewayOutEdges.Count == 0)
            return null;

        // 判断是条件网关还是单出边网关
        var hasCondition = gatewayOutEdges.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression));

        if (hasCondition && gatewayOutEdges.Count > 1)
        {
            // 条件网关：需要评估条件表达式
            _logger.LogInformation("[WorkflowApproval] 处理条件网关 - GatewayId: {GatewayId}, 条件分支数: {Count}",
                gatewayNode.Id, gatewayOutEdges.Count);

            var formData = await GetInstanceFormDataAsync(instance.FormRecordId);
            _logger.LogInformation("[WorkflowApproval] 获取表单数据 - InstanceCode: {InstanceCode}, FormData: {FormData}",
                instance.InstanceCode, formData?.Substring(0, Math.Min(200, formData?.Length ?? 0)));

            // 分离有条件的边和默认边
            var conditionalEdges = gatewayOutEdges.Where(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)).ToList();
            var defaultEdge = gatewayOutEdges.FirstOrDefault(e => string.IsNullOrWhiteSpace(e.ConditionExpression));

            // 按顺序评估条件分支（找到第一个满足条件的就停止）
            foreach (var edge in conditionalEdges)
            {
                _logger.LogInformation("[WorkflowApproval] 评估条件分支 - EdgeId: {EdgeId}, TargetNodeId: {TargetNodeId}, Condition: '{Condition}'",
                    edge.Id, edge.TargetNodeId, edge.ConditionExpression);

                var conditionResult = ConditionExpressionEvaluator.Evaluate(edge.ConditionExpression, formData);
                _logger.LogInformation("[WorkflowApproval] 条件表达式评估结果 - Expression: '{Expression}', Result: {Result}",
                    edge.ConditionExpression, conditionResult);

                if (conditionResult)
                {
                    _logger.LogInformation("[WorkflowApproval] 条件分支满足，选择该分支 - EdgeId: {EdgeId}, TargetNodeId: {TargetNodeId}",
                        edge.Id, edge.TargetNodeId);

                    var targetNode = dslDefinition.Nodes.FirstOrDefault(n => n.Id == edge.TargetNodeId);
                    if (targetNode != null)
                    {
                        var targetCode = targetNode.Code ?? targetNode.Id;
                        return targetCode;
                    }
                }
            }

            // 默认路径
            if (defaultEdge != null)
            {
                _logger.LogInformation("[WorkflowApproval] 所有条件都不满足，使用默认分支 - EdgeId: {EdgeId}, TargetNodeId: {TargetNodeId}",
                    defaultEdge.Id, defaultEdge.TargetNodeId);

                var targetNode = dslDefinition.Nodes.FirstOrDefault(n => n.Id == defaultEdge.TargetNodeId);
                if (targetNode != null)
                {
                    var targetCode = targetNode.Code ?? targetNode.Id;
                    return targetCode;
                }
            }
            else
            {
                _logger.LogWarning("[WorkflowApproval] 条件网关未找到满足条件的分支且无默认分支 - GatewayId: {GatewayId}",
                    gatewayNode.Id);
            }

            return null;
        }

        // 单出边网关，直接返回目标节点
        var gatewayOutEdge = gatewayOutEdges.First();
        var nodeAfterGateway = dslDefinition.Nodes.FirstOrDefault(n => n.Id == gatewayOutEdge.TargetNodeId);
        if (nodeAfterGateway == null)
            return null;

        return nodeAfterGateway.Type switch
        {
            WorkflowDslNodeType.UserTask => nodeAfterGateway.Code ?? nodeAfterGateway.Id,
            WorkflowDslNodeType.End => await HandleEndNodeAsync(instance, operatorId, operatorName),
            _ => null
        };
    }

    private async Task<string?> GetInstanceFormDataAsync(long? formRecordId)
    {
        if (!formRecordId.HasValue)
            return null;

        var formRecord = await _formRecordRep.GetByIdAsync(formRecordId.Value);
        return formRecord?.FormData;
    }

    private async Task TryCompleteWorkflowIfNoMoreStepsAsync(
        WorkflowInstance instance,
        WorkflowStepInstance currentStep,
        List<WorkflowStepInstance> allStepInstances,
        long operatorId,
        string operatorName)
    {
        var hasUncompletedSteps = allStepInstances.Any(s =>
            s.Id != currentStep.Id &&
            s.Status != (int)WorkflowStepStatusEnum.Completed);

        if (!hasUncompletedSteps)
        {
            await CompleteWorkflowAsync(instance, operatorId, operatorName, "所有节点审批完成，工作流已完成");
        }
    }

    private async Task CreateOrUpdateNextStepAsync(
        WorkflowInstance instance,
        string nextNodeCode,
        List<WorkflowStepInstance> allStepInstances,
        WorkflowTodo currentTodo)
    {
        var nextStepInstance = allStepInstances.FirstOrDefault(s => s.StepCode == nextNodeCode);

        if (nextStepInstance != null)
        {
            nextStepInstance.Status = (int)WorkflowStepStatusEnum.Pending;
            nextStepInstance.CompleteTime = null;
            nextStepInstance.ApprovalComment = null;
            nextStepInstance.CurrentApproverId = null;
            await _stepInstanceRep.UpdateAsync(nextStepInstance);
            await CreateNextNodeTodosAsync(instance, nextStepInstance, currentTodo);
        }
        else
        {
            var todoService = App.GetRequiredService<IWorkflowTodoService>();
            await todoService.CreateStepTodosAsync(instance.InstanceCode, nextNodeCode);
        }
    }

    private async Task CompleteWorkflowAsync(WorkflowInstance instance, long operatorId, string operatorName, string actionContent)
    {
        var latestInstance = await _instanceRep.GetByIdAsync(instance.Id);
        if (latestInstance == null || latestInstance.Status == (int)WorkflowStatusEnum.Completed)
            return;

        latestInstance.Status = (int)WorkflowStatusEnum.Completed;
        latestInstance.CompleteTime = DateTime.Now;
        await _instanceRep.UpdateAsync(latestInstance);

        await _logRep.InsertAsync(new WorkflowExecutionLog
        {
            InstanceId = latestInstance.Id,
            InstanceCode = latestInstance.InstanceCode,
            FlowId = latestInstance.FlowId,
            FlowCode = latestInstance.FlowCode,
            DefinitionId = latestInstance.DefinitionId,
            WorkflowCode = latestInstance.WorkflowCode,
            ActionType = "complete",
            OperatorId = operatorId,
            OperatorName = operatorName,
            ActionContent = actionContent,
            Result = "success"
        });

        await _notificationService.SendWorkflowEndNotificationAsync(latestInstance, "完成", null);

        // 调用业务模块回调接口（审批通过）
        await NotifyBusinessModuleAsync(latestInstance, approved: true, comment: null);
    }

    private async Task CreateNextNodeTodosAsync(WorkflowInstance instance, WorkflowStepInstance nextStepInstance, WorkflowTodo currentTodo)
    {
        // 获取审批人类型和范围
        var approverType = nextStepInstance.ApproverType;
        var approverScope = nextStepInstance.ApproverScope;

        List<long> nextApproverIds;

        // 如果审批人类型是角色或部门，需要重新查询（因为成员可能已经变化）
        // 如果是用户类型，可以使用保存的 ApproverIds
        if (approverType is "role" or "指定角色" or "dept" or "指定部门" or "org")
        {
            // 重新查询审批人
            var todoService = App.GetRequiredService<IWorkflowTodoService>();
            // 通过 CreateStepTodosAsync 重新创建待办，它会重新查询审批人
            // 但为了避免重复创建，我们需要先删除旧的待办或者直接使用查询逻辑
            // 更好的方式是调用 CreateStepTodosAsync，它会处理重复检查
            await todoService.CreateStepTodosAsync(instance.InstanceCode, nextStepInstance.StepCode, nextStepInstance.Id);
            return;
        }
        else
        {
            // 用户类型：使用保存的 ApproverIds
            if (string.IsNullOrWhiteSpace(nextStepInstance.ApproverIds))
            {
                _logger.LogWarning("[WorkflowApproval] 步骤实例未配置审批人ID - StepInstanceId: {StepInstanceId}", nextStepInstance.Id);
                return;
            }

            nextApproverIds = nextStepInstance.ApproverIds
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(id => long.TryParse(id.Trim(), out var uid) ? uid : (long?)null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .ToList();

            if (nextApproverIds.Count == 0)
            {
                _logger.LogWarning("[WorkflowApproval] 步骤实例审批人ID列表为空 - StepInstanceId: {StepInstanceId}", nextStepInstance.Id);
                return;
            }
        }

        var approverNamesDict = await WorkflowUserHelper.GetUserNamesByIdsAsync(nextApproverIds);

        var existingTodos = await _todoRep.GetListAsync(t =>
            t.InstanceId == instance.Id &&
            t.StepInstanceId == nextStepInstance.Id &&
            nextApproverIds.Contains(t.TodoUserId) &&
            t.Status == 0);
        var existingTodoUserIds = existingTodos.Select(t => t.TodoUserId).ToHashSet();

        var newTodos = nextApproverIds
            .Where(id => !existingTodoUserIds.Contains(id))
            .Select(approverId => new WorkflowTodo
            {
                InstanceId = instance.Id,
                InstanceCode = instance.InstanceCode,
                WorkflowCode = instance.WorkflowCode,
                FlowCode = instance.FlowCode,
                StepInstanceId = nextStepInstance.Id,
                StepCode = nextStepInstance.StepCode,
                Title = $"审批：{nextStepInstance.StepName}",
                BusinessType = currentTodo.BusinessType,
                BusinessId = currentTodo.BusinessId,
                BusinessModule = currentTodo.BusinessModule,
                TodoType = "todo",
                TodoUserId = approverId,
                TodoUserName = approverNamesDict.GetValueOrDefault(approverId) ?? $"用户{approverId}",
                StarterId = instance.StarterId,
                StarterName = instance.StarterName,
                Priority = 1,
                Status = 0,
                ActionUrl = currentTodo.ActionUrl
            }).ToList();

        if (newTodos.Count > 0)
        {
            await _todoRep.InsertRangeAsync(newTodos);
            await _notificationService.SendTodoCreatedNotificationsAsync(instance, nextStepInstance, newTodos);
        }
    }

    #endregion 流程推进

    #region 拒绝处理

    private async Task HandleRejectWorkflowAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        long operatorId,
        string operatorName,
        string? comment)
    {
        var rejectStrategy = await _rejectService.GetRejectStrategyAsync(instance, stepInstance.StepCode);

        switch (rejectStrategy)
        {
            case "previous":
                await _rejectService.RejectToPreviousNodeAsync(instance, stepInstance, operatorId, operatorName, comment);
                break;

            case "starter":
                await _rejectService.RejectToStarterNodeAsync(instance, stepInstance, operatorId, operatorName, comment);
                break;

            default:
                await TerminateWorkflowAsync(instance, stepInstance, todo, operatorId, operatorName, comment);
                break;
        }
    }

    private async Task TerminateWorkflowAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        long operatorId,
        string operatorName,
        string? comment)
    {
        var otherPendingTodos = await _todoRep.GetListAsync(t =>
            t.InstanceId == instance.Id &&
            t.Id != todo.Id &&
            t.Status == 0 &&
            t.IsDelete == false);

        foreach (var pendingTodo in otherPendingTodos)
        {
            pendingTodo.Status = 1;
            pendingTodo.HandleTime = DateTime.Now;
            pendingTodo.HandleComment = $"因流程终止而取消：{comment}";
            await _todoRep.UpdateAsync(pendingTodo);
        }

        instance.Status = (int)WorkflowStatusEnum.Terminated;
        instance.CompleteTime = DateTime.Now;
        await _instanceRep.UpdateAsync(instance);

        try
        {
            await _workflowCoreService.TerminateWorkflowAsync(instance.InstanceCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "终止 WorkflowCore 实例失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
        }

        await _logRep.InsertAsync(new WorkflowExecutionLog
        {
            InstanceId = instance.Id,
            InstanceCode = instance.InstanceCode,
            StepId = stepInstance.Id,
            StepCode = stepInstance.StepCode,
            FlowId = instance.FlowId,
            FlowCode = instance.FlowCode,
            DefinitionId = instance.DefinitionId,
            WorkflowCode = instance.WorkflowCode,
            ActionType = "terminate",
            OperatorId = operatorId,
            OperatorName = operatorName,
            ActionContent = $"审批拒绝，流程终止：{stepInstance.StepName}；审批意见：{comment ?? "无"}",
            Result = "success"
        });

        await _notificationService.SendWorkflowEndNotificationAsync(instance, "终止", $"审批拒绝：{comment}");

        // 调用业务模块回调接口（审批拒绝）
        await NotifyBusinessModuleAsync(instance, approved: false, comment: comment);
    }

    /// <summary>
    /// 通知业务模块工作流完成
    /// </summary>
    private async Task NotifyBusinessModuleAsync(WorkflowInstance instance, bool approved, string? comment)
    {
        // 如果没有业务模块信息，跳过回调
        if (string.IsNullOrWhiteSpace(instance.BusinessModule) || !instance.BusinessId.HasValue)
        {
            _logger.LogDebug("工作流实例无业务模块信息，跳过回调 - InstanceCode: {InstanceCode}", instance.InstanceCode);
            return;
        }

        // 优先从 DI 容器查找业务模块的处理器
        var handlers = App.GetService<IEnumerable<IWorkflowCompletedHandler>>();
        var handler = handlers?.FirstOrDefault(h =>
            string.Equals(h.BusinessModule, instance.BusinessModule, StringComparison.OrdinalIgnoreCase));

        if (handler != null)
        {
            try
            {
                _logger.LogInformation("通过 DI Handler 处理工作流完成回调 - BusinessModule: {BusinessModule}, BusinessId: {BusinessId}",
                    instance.BusinessModule, instance.BusinessId.Value);
                await handler.HandleAsync(new WorkflowCompletedContext
                {
                    InstanceCode = instance.InstanceCode,
                    BusinessModule = instance.BusinessModule,
                    BusinessId = instance.BusinessId.Value,
                    Approved = approved,
                    Comment = comment,
                });
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DI Handler 处理工作流完成回调失败 - BusinessModule: {BusinessModule}, BusinessId: {BusinessId}",
                    instance.BusinessModule, instance.BusinessId.Value);
                throw;
            }
        }

        try
        {
            // 构建回调数据
            var callbackData = new
            {
                InstanceCode = instance.InstanceCode,
                BusinessModule = instance.BusinessModule,
                BusinessId = instance.BusinessId.Value,
                Approved = approved,
                Comment = comment
            };

            // 使用 HttpClient 调用回调接口
            var callbackOptions = GetCallbackOptions();
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromSeconds(callbackOptions.TimeoutSeconds);

            var callbackUrl = ResolveBusinessModuleCallbackUrl(instance.BusinessModule);
            var requestUri = BuildRequestUri(callbackUrl);
            var response = await httpClient.PostAsJsonAsync(requestUri, callbackData);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("业务模块回调成功 - BusinessModule: {BusinessModule}, BusinessId: {BusinessId}, Approved: {Approved}, Url: {Url}",
                    instance.BusinessModule, instance.BusinessId.Value, approved, requestUri);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("业务模块回调失败 - BusinessModule: {BusinessModule}, BusinessId: {BusinessId}, StatusCode: {StatusCode}, Url: {Url}, Error: {Error}",
                    instance.BusinessModule, instance.BusinessId.Value, response.StatusCode, requestUri, errorContent);
            }
        }
        catch (Exception ex)
        {
            // 回调失败不影响主流程，只记录日志
            _logger.LogError(ex, "调用业务模块回调接口失败 - BusinessModule: {BusinessModule}, BusinessId: {BusinessId}, InstanceCode: {InstanceCode}",
                instance.BusinessModule, instance.BusinessId.Value, instance.InstanceCode);
        }
    }

    #endregion 拒绝处理

    #region 日志记录

    private async Task CreateExecutionLogAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        string action,
        long operatorId,
        string operatorName,
        ApproveWorkflowInput input)
    {
        var actionType = action switch
        {
            ActionApprove => WorkflowActionTypeEnum.Approve.ToString().ToLower(),
            ActionReject => WorkflowActionTypeEnum.Reject.ToString().ToLower(),
            _ => ActionTransfer
        };

        var actionContent = action switch
        {
            ActionApprove => $"审批通过：{stepInstance.StepName}",
            ActionReject => $"审批拒绝：{stepInstance.StepName}",
            _ => $"转办给：{input.NextApproverName ?? input.NextApproverId.ToString()}"
        };

        if (!string.IsNullOrWhiteSpace(input.Comment))
            actionContent += $"；审批意见：{input.Comment}";

        await _logRep.InsertAsync(new WorkflowExecutionLog
        {
            InstanceId = instance.Id,
            InstanceCode = instance.InstanceCode,
            StepId = stepInstance.Id,
            StepCode = stepInstance.StepCode,
            FlowId = instance.FlowId,
            FlowCode = instance.FlowCode,
            DefinitionId = instance.DefinitionId,
            WorkflowCode = instance.WorkflowCode,
            ActionType = actionType,
            OperatorId = operatorId,
            OperatorName = operatorName,
            ActionContent = actionContent,
            ActionData = JsonSerializer.Serialize(new
            {
                TodoId = todo.Id,
                action,
                input.Comment,
                input.NextApproverId
            }),
            Result = "success"
        });
    }

    private async Task LogErrorAsync(WorkflowInstance instance, WorkflowStepInstance stepInstance, long operatorId, string operatorName, Exception ex)
    {
        var errorMessage = ex.ToString();
        await _logRep.InsertAsync(new WorkflowExecutionLog
        {
            InstanceId = instance.Id,
            InstanceCode = instance.InstanceCode,
            StepId = stepInstance.Id,
            StepCode = stepInstance.StepCode,
            FlowId = instance.FlowId,
            FlowCode = instance.FlowCode,
            DefinitionId = instance.DefinitionId,
            WorkflowCode = instance.WorkflowCode,
            ActionType = "error",
            OperatorId = operatorId,
            OperatorName = operatorName,
            ActionContent = $"推进流程失败：{ex.Message}",
            Result = "error",
            ErrorMessage = errorMessage.Length > 512 ? errorMessage[..512] : errorMessage
        });
    }

    private static string GetActionMessage(string action) => action switch
    {
        ActionApprove => "审批通过",
        ActionReject => "审批拒绝",
        _ => "转办成功"
    };

    #endregion 日志记录

    #region 审批完成回调

    /// <summary>
    /// 执行审批完成回调，并根据节点配置创建抄送待办
    /// </summary>
    private async Task ExecuteApprovalCallbackAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        string action,
        long operatorId,
        string operatorName,
        string? comment)
    {
        try
        {
            // 获取流程定义
            var definition = await _definitionRep.GetFirstAsync(d => d.Id == instance.DefinitionId);
            if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
            {
                _logger.LogDebug("审批回调：流程定义不存在或定义JSON为空 - InstanceCode: {InstanceCode}", instance.InstanceCode);
                return;
            }

            var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
            if (dslDefinition == null || dslDefinition.Nodes == null)
            {
                _logger.LogDebug("审批回调：DSL定义解析失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
                return;
            }

            // 查找当前步骤对应的节点
            var currentNode = dslDefinition.Nodes.FirstOrDefault(n =>
                n.Id == stepInstance.StepCode || n.Code == stepInstance.StepCode);
            if (currentNode == null)
            {
                _logger.LogDebug("审批回调：未找到对应的节点 - StepCode: {StepCode}", stepInstance.StepCode);
                return;
            }

            // 检查节点类型是否为审批节点（user-node）
            if (currentNode.Type != WorkflowDslNodeType.UserTask)
            {
                _logger.LogDebug("审批回调：节点类型不是审批节点 - StepCode: {StepCode}, Type: {Type}",
                    stepInstance.StepCode, currentNode.Type);
                return;
            }

            // 先处理抄送配置（仅审批通过后执行）
            if (string.Equals(action, ActionApprove, StringComparison.OrdinalIgnoreCase) && currentNode.Properties != null)
            {
                currentNode.Properties.TryGetValue("ccType", out var ccTypeObj);
                currentNode.Properties.TryGetValue("ccScope", out var ccScopeObj);
                var ccType = ccTypeObj?.ToString();
                var ccScope = ccScopeObj?.ToString();

                if (!string.IsNullOrWhiteSpace(ccType))
                {
                    var todoService = App.GetRequiredService<IWorkflowTodoService>();
                    await todoService.CreateCcTodosAsync(instance, stepInstance, ccType, ccScope);
                }
            }

            // 获取节点属性中的回调配置
            if (currentNode.Properties == null ||
                !currentNode.Properties.TryGetValue("callbackUrl", out var callbackUrlObj) ||
                callbackUrlObj == null)
            {
                _logger.LogDebug("审批回调：未配置回调地址 - StepCode: {StepCode}", stepInstance.StepCode);
                return;
            }

            var callbackUrl = callbackUrlObj.ToString();
            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                return;
            }

            // 获取其他回调配置
            var httpMethod = currentNode.Properties.TryGetValue("callbackHttpMethod", out var methodObj)
                ? methodObj?.ToString()?.ToUpper() ?? "POST"
                : "POST";
            var headersStr = currentNode.Properties.TryGetValue("callbackHeaders", out var headersObj)
                ? headersObj?.ToString()
                : null;
            var bodyStr = currentNode.Properties.TryGetValue("callbackBody", out var bodyObj)
                ? bodyObj?.ToString()
                : null;

            // 获取表单数据
            var formData = await GetFormDataAsync(instance.InstanceCode);

            // 替换URL中的变量
            var finalUrl = await ReplaceVariablesAsync(callbackUrl, instance, stepInstance, todo, action, operatorId, operatorName, comment, formData);

            // 解析请求头
            var headers = ParseHeaders(headersStr);

            // 替换请求体中的变量（GET请求不使用Body）
            string? finalBody = null;
            if (!string.IsNullOrWhiteSpace(bodyStr) && httpMethod != "GET")
            {
                finalBody = await ReplaceVariablesAsync(bodyStr, instance, stepInstance, todo, action, operatorId, operatorName, comment, formData);
            }

            // 执行HTTP请求
            await ExecuteHttpRequestAsync(httpMethod, finalUrl, headers, finalBody, instance, stepInstance, operatorId, operatorName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行审批回调或抄送逻辑失败 - InstanceCode: {InstanceCode}, StepCode: {StepCode}, OperatorId: {OperatorId}",
                instance.InstanceCode, stepInstance.StepCode, operatorId);

            if (!GetCallbackOptions().IgnoreFailure)
            {
                throw;
            }
        }
    }

    /// <summary>
    /// 获取表单数据
    /// </summary>
    private async Task<Dictionary<string, object>?> GetFormDataAsync(string instanceCode)
    {
        try
        {
            var formRecord = await _formRecordRep.GetFirstAsync(f => f.InstanceCode == instanceCode);
            if (formRecord == null || string.IsNullOrWhiteSpace(formRecord.FormData))
            {
                return null;
            }

            var formDataDict = JsonSerializer.Deserialize<Dictionary<string, object>>(formRecord.FormData);
            return formDataDict;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取表单数据失败 - InstanceCode: {InstanceCode}", instanceCode);
            return null;
        }
    }

    /// <summary>
    /// 解析请求头字符串为字典
    /// </summary>
    private Dictionary<string, string> ParseHeaders(string? headersStr)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(headersStr))
            return headers;

        var lines = headersStr.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
                continue;

            var colonIndex = trimmed.IndexOf(':');
            if (colonIndex <= 0)
                continue;

            var key = trimmed.Substring(0, colonIndex).Trim();
            var value = trimmed.Substring(colonIndex + 1).Trim();

            if (!string.IsNullOrWhiteSpace(key))
            {
                headers[key] = value;
            }
        }

        return headers;
    }

    /// <summary>
    /// 替换变量
    /// </summary>
    private async Task<string> ReplaceVariablesAsync(
        string template,
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowTodo todo,
        string action,
        long operatorId,
        string operatorName,
        string? comment,
        Dictionary<string, object>? formData)
    {
        if (string.IsNullOrWhiteSpace(template))
            return template;

        var result = template;

        // 替换基础变量
        result = result.Replace("{{instanceCode}}", instance.InstanceCode ?? "", StringComparison.OrdinalIgnoreCase);
        result = result.Replace("{{stepInstance.stepCode}}", stepInstance.StepCode ?? "", StringComparison.OrdinalIgnoreCase);
        result = result.Replace("{{stepInstance.stepName}}", stepInstance.StepName ?? "", StringComparison.OrdinalIgnoreCase);
        result = result.Replace("{{operatorId}}", operatorId.ToString(), StringComparison.OrdinalIgnoreCase);
        result = result.Replace("{{operatorName}}", operatorName ?? "", StringComparison.OrdinalIgnoreCase);
        result = result.Replace("{{comment}}", comment ?? "", StringComparison.OrdinalIgnoreCase);
        result = result.Replace("{{approvalStatus}}", action ?? "", StringComparison.OrdinalIgnoreCase);
        result = result.Replace("{{action}}", action ?? "", StringComparison.OrdinalIgnoreCase);

        // 替换业务相关变量
        result = result.Replace("{{businessId}}", instance.BusinessId?.ToString() ?? "", StringComparison.OrdinalIgnoreCase);
        result = result.Replace("{{businessModule}}", instance.BusinessModule ?? "", StringComparison.OrdinalIgnoreCase);

        // 替换表单数据变量
        if (formData != null)
        {
            // 替换完整的formData（JSON字符串）
            try
            {
                var formDataJson = JsonSerializer.Serialize(formData, JsonValueSerializeOptions);
                result = result.Replace("{{formData}}", formDataJson, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "序列化表单数据失败");
            }

            // 替换formData.fieldName格式的变量
            // 支持大小写不敏感的字段名匹配
            var regex = new System.Text.RegularExpressions.Regex(@"\{\{formData\.([a-zA-Z_][a-zA-Z0-9_]*)\}\}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            result = regex.Replace(result, match =>
            {
                var requestedFieldName = match.Groups[1].Value;

                // 先尝试精确匹配（保持大小写敏感）
                if (formData.TryGetValue(requestedFieldName, out var value))
                {
                    return SerializeFormDataValue(value);
                }

                // 如果精确匹配失败，尝试大小写不敏感匹配
                var matchedKey = formData.Keys.FirstOrDefault(k =>
                    string.Equals(k, requestedFieldName, StringComparison.OrdinalIgnoreCase));

                if (matchedKey != null && formData.TryGetValue(matchedKey, out value))
                {
                    return SerializeFormDataValue(value);
                }

                _logger.LogWarning("变量替换：未找到表单字段 - FieldName: {FieldName}, 可用字段: {AvailableFields}",
                    requestedFieldName, string.Join(", ", formData.Keys));
                return "null";
            });
        }
        else
        {
            // 如果没有表单数据，将formData相关变量替换为null或空字符串
            result = result.Replace("{{formData}}", "{}", StringComparison.OrdinalIgnoreCase);
            var regex = new System.Text.RegularExpressions.Regex(@"\{\{formData\.\w+\}\}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            result = regex.Replace(result, "null");
        }

        return result;
    }

    /// <summary>
    /// 序列化表单数据值（用于JSON请求体中的值替换）
    /// 使用不转义中文的选项，确保中文字符正常显示
    /// </summary>
    private static readonly JsonSerializerOptions JsonValueSerializeOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// 序列化表单数据值
    /// </summary>
    private string SerializeFormDataValue(object? value)
    {
        if (value == null)
            return "null";

        // 如果是字符串，需要添加引号并转义（但不转义中文字符）
        if (value is string strValue)
        {
            // 使用不转义中文的 JsonSerializer 选项
            return JsonSerializer.Serialize(strValue, JsonValueSerializeOptions);
        }

        // 如果是数字、布尔值等，直接序列化（不添加引号）
        if (value is System.Text.Json.JsonElement jsonElement)
        {
            // JsonElement 需要特殊处理
            switch (jsonElement.ValueKind)
            {
                case System.Text.Json.JsonValueKind.String:
                    var str = jsonElement.GetString();
                    return JsonSerializer.Serialize(str, JsonValueSerializeOptions);

                case System.Text.Json.JsonValueKind.Number:
                case System.Text.Json.JsonValueKind.True:
                case System.Text.Json.JsonValueKind.False:
                case System.Text.Json.JsonValueKind.Null:
                    return jsonElement.GetRawText();

                default:
                    return jsonElement.GetRawText();
            }
        }

        // 其他类型直接序列化（使用不转义中文的选项）
        try
        {
            return JsonSerializer.Serialize(value, JsonValueSerializeOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "序列化表单字段值失败 - ValueType: {Type}, Value: {Value}",
                value.GetType().Name, value.ToString());
            return value.ToString() ?? "null";
        }
    }

    /// <summary>
    /// 执行HTTP请求（带重试机制）
    /// </summary>
    private async Task ExecuteHttpRequestAsync(
        string httpMethod,
        string url,
        Dictionary<string, string> headers,
        string? body,
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        long operatorId,
        string operatorName)
    {
        var options = GetCallbackOptions();
        var maxRetries = options.RetryCount;
        var retryInterval = TimeSpan.FromSeconds(options.RetryIntervalSeconds);
        var timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

        Exception? lastException = null;
        HttpResponseMessage? lastResponse = null;

        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                if (attempt > 0)
                {
                    _logger.LogInformation("审批回调重试 - InstanceCode: {InstanceCode}, StepCode: {StepCode}, Attempt: {Attempt}/{MaxRetries}, URL: {Url}",
                        instance.InstanceCode, stepInstance.StepCode, attempt, maxRetries, url);
                    await Task.Delay(retryInterval);
                }

                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = timeout;
                var requestUri = BuildRequestUri(url);

                // 创建HTTP请求消息
                var method = new HttpMethod(httpMethod.ToUpper());
                var request = new HttpRequestMessage(method, requestUri);

                // 设置请求头（排除Content-Type和Content-Length，它们会在设置Body时自动设置）
                foreach (var header in headers)
                {
                    if (header.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase) ||
                        header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                        continue;

                    request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }

                // 设置请求体（如果需要）
                if (!string.IsNullOrWhiteSpace(body) && httpMethod.ToUpper() != "GET" && httpMethod.ToUpper() != "DELETE")
                {
                    var contentType = headers.ContainsKey("Content-Type") ? headers["Content-Type"] : "application/json";
                    var content = new StringContent(body, System.Text.Encoding.UTF8, contentType);
                    request.Content = content;
                }

                // 执行请求
                var response = await httpClient.SendAsync(request);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    if (options.EnableDetailedLogging)
                    {
                        _logger.LogInformation("审批回调成功 - InstanceCode: {InstanceCode}, StepCode: {StepCode}, Method: {Method}, URL: {Url}, StatusCode: {StatusCode}, Attempt: {Attempt}",
                            instance.InstanceCode, stepInstance.StepCode, httpMethod, url, response.StatusCode, attempt + 1);
                    }

                    // 记录成功日志
                    await LogCallbackResultAsync(instance, stepInstance, operatorId, operatorName, httpMethod, url,
                        (int)response.StatusCode, responseContent, true, attempt);
                    return; // 成功，退出重试循环
                }
                else
                {
                    lastResponse = response;
                    if (attempt < maxRetries)
                    {
                        _logger.LogWarning("审批回调失败，将重试 - InstanceCode: {InstanceCode}, StepCode: {StepCode}, Method: {Method}, URL: {Url}, StatusCode: {StatusCode}, Attempt: {Attempt}/{MaxRetries}",
                            instance.InstanceCode, stepInstance.StepCode, httpMethod, url, response.StatusCode, attempt + 1, maxRetries);
                        // 继续重试
                        continue;
                    }
                    else
                    {
                        _logger.LogError("审批回调失败，已达最大重试次数 - InstanceCode: {InstanceCode}, StepCode: {StepCode}, Method: {Method}, URL: {Url}, StatusCode: {StatusCode}, Response: {Response}",
                            instance.InstanceCode, stepInstance.StepCode, httpMethod, url, response.StatusCode, responseContent);
                    }
                }
            }
            catch (Exception ex)
            {
                lastException = ex;
                if (attempt < maxRetries)
                {
                    _logger.LogWarning(ex, "审批回调异常，将重试 - InstanceCode: {InstanceCode}, StepCode: {StepCode}, URL: {Url}, Attempt: {Attempt}/{MaxRetries}",
                        instance.InstanceCode, stepInstance.StepCode, url, attempt + 1, maxRetries);
                    // 继续重试
                    continue;
                }
                else
                {
                    _logger.LogError(ex, "审批回调异常，已达最大重试次数 - InstanceCode: {InstanceCode}, StepCode: {StepCode}, URL: {Url}",
                        instance.InstanceCode, stepInstance.StepCode, url);
                }
            }
        }

        // 所有重试都失败，记录错误日志
        var errorMessage = lastException?.Message ?? (lastResponse != null ? $"HTTP {lastResponse.StatusCode}" : "未知错误");
        await LogCallbackResultAsync(instance, stepInstance, operatorId, operatorName, httpMethod, url,
            lastResponse != null ? (int)lastResponse.StatusCode : 0, errorMessage, false, maxRetries);

        // 根据配置决定是否抛出异常
        if (!options.IgnoreFailure)
        {
            throw new Exception($"审批回调失败：{errorMessage}");
        }
    }

    private string ResolveBusinessModuleCallbackUrl(string businessModule)
    {
        var template = string.IsNullOrWhiteSpace(_workFlowOptions.BusinessModuleCallbackRouteTemplate)
            ? "/api/demo/{businessModuleLower}/workflow/callback"
            : _workFlowOptions.BusinessModuleCallbackRouteTemplate;

        return template
            .Replace("{businessModuleLower}", businessModule.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase)
            .Replace("{businessModule}", businessModule, StringComparison.OrdinalIgnoreCase);
    }

    private Uri BuildRequestUri(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var absoluteUri))
            return absoluteUri;

        var baseUrl = ResolveApplicationBaseUrl();
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new InvalidOperationException($"无法解析相对回调地址 '{url}'，请配置 WorkFlow:BaseUrl。");

        return new Uri(new Uri(EnsureTrailingSlash(baseUrl)), url.TrimStart('/'));
    }

    private string ResolveApplicationBaseUrl()
    {
        var request = App.HttpContext?.Request;
        if (request != null)
        {
            var scheme = GetForwardedHeaderValue(request.Headers, "X-Forwarded-Proto") ?? request.Scheme;
            var host = GetForwardedHeaderValue(request.Headers, "X-Forwarded-Host") ?? request.Host.Value;
            var pathBase = GetForwardedHeaderValue(request.Headers, "X-Forwarded-Prefix")
                ?? GetForwardedHeaderValue(request.Headers, "X-Original-Prefix")
                ?? request.PathBase.Value;

            if (!string.IsNullOrWhiteSpace(host))
                return CombineBaseUrl(scheme, host, pathBase);
        }

        return NormalizeBaseUrl(_workFlowOptions.BaseUrl);
    }

    private static string? GetForwardedHeaderValue(IHeaderDictionary headers, string headerName)
    {
        if (!headers.TryGetValue(headerName, out var values))
            return null;

        var value = values.ToString();
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var firstValue = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        return string.IsNullOrWhiteSpace(firstValue) ? null : firstValue;
    }

    private static string CombineBaseUrl(string scheme, string host, string? pathBase)
    {
        var origin = NormalizeBaseUrl($"{scheme}://{host}");
        if (string.IsNullOrWhiteSpace(pathBase))
            return origin;

        return $"{origin}/{pathBase.Trim('/')}";
    }

    private static string NormalizeBaseUrl(string? baseUrl)
    {
        return string.IsNullOrWhiteSpace(baseUrl)
            ? string.Empty
            : baseUrl.Trim().TrimEnd('/');
    }

    private static string EnsureTrailingSlash(string baseUrl)
    {
        return string.IsNullOrWhiteSpace(baseUrl) || baseUrl.EndsWith("/", StringComparison.Ordinal)
            ? baseUrl
            : baseUrl + "/";
    }

    /// <summary>
    /// 记录回调结果日志
    /// </summary>
    private async Task LogCallbackResultAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        long operatorId,
        string operatorName,
        string httpMethod,
        string url,
        int statusCode,
        string responseContent,
        bool success,
        int attempt)
    {
        await _logRep.InsertAsync(new WorkflowExecutionLog
        {
            InstanceId = instance.Id,
            InstanceCode = instance.InstanceCode,
            StepId = stepInstance.Id,
            StepCode = stepInstance.StepCode,
            FlowId = instance.FlowId,
            FlowCode = instance.FlowCode,
            DefinitionId = instance.DefinitionId,
            WorkflowCode = instance.WorkflowCode,
            ActionType = success ? "callback" : "callback_error",
            OperatorId = operatorId,
            OperatorName = operatorName,
            ActionContent = $"审批完成回调 - {httpMethod} {url} (尝试 {attempt + 1})",
            ActionData = JsonSerializer.Serialize(new
            {
                Method = httpMethod,
                Url = url,
                StatusCode = statusCode,
                Attempt = attempt + 1,
                Response = responseContent.Length > 512 ? responseContent[..512] : responseContent
            }),
            Result = success ? "success" : "error",
            ErrorMessage = success ? null : (responseContent.Length > 512 ? responseContent[..512] : responseContent)
        });
    }

    /// <summary>
    /// 获取回调配置选项
    /// </summary>
    private CallbackOptions GetCallbackOptions()
    {
        try
        {
            var options = App.GetOptions<WorkFlowOptions>();
            return options?.Callback ?? new CallbackOptions();
        }
        catch
        {
            return new CallbackOptions();
        }
    }

    #endregion 审批完成回调
}