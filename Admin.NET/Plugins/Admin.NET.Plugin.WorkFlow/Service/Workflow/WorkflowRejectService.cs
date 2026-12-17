// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;
using WorkflowCore.Interface;
using WorkflowCore.Models;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流驳回服务
/// </summary>
public class WorkflowRejectService : ITransient
{
    private readonly SqlSugarRepository<WorkflowDefinition> _definitionRep;
    private readonly SqlSugarRepository<WorkflowInstance> _instanceRep;
    private readonly SqlSugarRepository<WorkflowStepInstance> _stepInstanceRep;
    private readonly SqlSugarRepository<WorkflowTodo> _todoRep;
    private readonly SqlSugarRepository<WorkflowExecutionLog> _logRep;
    private readonly SqlSugarRepository<SysUser> _userRep;
    private readonly SqlSugarRepository<SysRole> _roleRep;
    private readonly SqlSugarRepository<SysOrg> _orgRep;
    private readonly SysUserRoleService _userRoleService;
    private readonly SysOrgService _orgService;
    private readonly IWorkflowCoreService _workflowCoreService;
    private readonly IPersistenceProvider _persistenceProvider;
    private readonly WorkflowNotificationService _notificationService;
    private readonly ILogger<WorkflowRejectService> _logger;

    public WorkflowRejectService(
        SqlSugarRepository<WorkflowDefinition> definitionRep,
        SqlSugarRepository<WorkflowInstance> instanceRep,
        SqlSugarRepository<WorkflowStepInstance> stepInstanceRep,
        SqlSugarRepository<WorkflowTodo> todoRep,
        SqlSugarRepository<WorkflowExecutionLog> logRep,
        SqlSugarRepository<SysUser> userRep,
        SqlSugarRepository<SysRole> roleRep,
        SqlSugarRepository<SysOrg> orgRep,
        SysUserRoleService userRoleService,
        SysOrgService orgService,
        IWorkflowCoreService workflowCoreService,
        IPersistenceProvider persistenceProvider,
        WorkflowNotificationService notificationService,
        ILogger<WorkflowRejectService> logger)
    {
        _definitionRep = definitionRep;
        _instanceRep = instanceRep;
        _stepInstanceRep = stepInstanceRep;
        _todoRep = todoRep;
        _logRep = logRep;
        _userRep = userRep;
        _roleRep = roleRep;
        _orgRep = orgRep;
        _userRoleService = userRoleService;
        _orgService = orgService;
        _workflowCoreService = workflowCoreService;
        _persistenceProvider = persistenceProvider;
        _notificationService = notificationService;
        _logger = logger;
    }

    #region 公共方法

    /// <summary>
    /// 获取节点的驳回规则
    /// </summary>
    public async Task<string> GetRejectStrategyAsync(WorkflowInstance instance, string stepCode)
    {
        try
        {
            if (instance.DefinitionId <= 0)
            {
                return "terminate";
            }

            var definition = await _definitionRep.GetByIdAsync(instance.DefinitionId);
            if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
            {
                return "terminate";
            }

            var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
            if (dslDefinition?.Nodes == null || dslDefinition.Nodes.Count == 0)
            {
                return "terminate";
            }

            var currentNode = dslDefinition.Nodes.FirstOrDefault(n => n.Code == stepCode || n.Id == stepCode);
            if (currentNode == null)
            {
                return "terminate";
            }

            // 优先从 Approval 中获取驳回规则
            if (currentNode.Approval != null && !string.IsNullOrWhiteSpace(currentNode.Approval.RejectStrategy))
            {
                return currentNode.Approval.RejectStrategy;
            }

            // 其次从节点属性中获取驳回规则
            if (currentNode.Properties != null &&
                currentNode.Properties.TryGetValue("rejectStrategy", out var rejectStrategyObj))
            {
                var strategy = rejectStrategyObj?.ToString() ?? "terminate";
                return strategy;
            }

            return "terminate";
        }
        catch
        {
            return "terminate";
        }
    }

    /// <summary>
    /// 回退到上一个节点
    /// </summary>
    public async Task RejectToPreviousNodeAsync(
        WorkflowInstance instance,
        WorkflowStepInstance currentStepInstance,
        long operatorId,
        string operatorName,
        string? comment)
    {
        try
        {
            // 1. 查找上一个节点
            var (targetStepCodes, dslDefinition) = await FindPreviousTargetStepCodesAsync(instance, currentStepInstance);

            if (targetStepCodes.Count == 0)
            {
                await TerminateWorkflowAsync(instance);
                return;
            }

            // 2. 验证目标步骤实例存在
            var previousStepInstances = await _stepInstanceRep.GetListAsync(s =>
                s.InstanceId == instance.Id &&
                targetStepCodes.Contains(s.StepCode) &&
                s.IsDelete == false);

            if (previousStepInstances.Count == 0)
            {
                await TerminateWorkflowAsync(instance);
                return;
            }

            // 3. 更新当前步骤实例状态为已拒绝
            currentStepInstance.Status = (int)WorkflowStepStatusEnum.Rejected;
            currentStepInstance.CompleteTime = DateTime.Now;
            currentStepInstance.ApprovalComment = comment;
            await _stepInstanceRep.UpdateAsync(currentStepInstance);

            // 4. 取消当前步骤及后续步骤的所有待办
            var businessInfo = await CancelPendingTodosAsync(instance.Id, currentStepInstance.Id, comment);

            // 5. 取消后续步骤实例的状态（设置为待处理或删除）
            await CancelSubsequentStepInstancesAsync(instance.Id, currentStepInstance.StepCode, dslDefinition);

            // 6. 为每个目标节点重置状态并创建待办
            foreach (var targetStepCode in targetStepCodes)
            {
                await ResetStepAndCreateTodosAsync(instance, targetStepCode, businessInfo);
            }

            // 7. 确保实例状态为运行中
            await EnsureInstanceRunningAsync(instance);

            // 8. 同步 WorkflowCore 实例状态
            await SyncWorkflowCoreStateAsync(instance);

            // 9. 记录驳回日志
            await LogRejectAsync(instance, currentStepInstance, targetStepCodes, operatorId, operatorName, comment);

            // 10. 发布 WorkflowCore 驳回事件
            await PublishRejectEventsAsync(instance, targetStepCodes, comment);
        }
        catch
        {
            await TerminateWorkflowAsync(instance);
            throw;
        }
    }

    /// <summary>
    /// 回退到发起节点
    /// </summary>
    public async Task RejectToStarterNodeAsync(
        WorkflowInstance instance,
        WorkflowStepInstance currentStepInstance,
        long operatorId,
        string operatorName,
        string? comment)
    {
        try
        {
            // 1. 查找发起节点
            var startStepInstance = await FindStarterStepInstanceAsync(instance);
            if (startStepInstance == null)
            {
                await TerminateWorkflowAsync(instance);
                return;
            }

            // 2. 获取业务信息并取消当前待办
            var businessInfo = await CancelPendingTodosAsync(instance.Id, currentStepInstance.Id, comment);

            // 3. 重置发起节点状态
            startStepInstance.Status = (int)WorkflowStepStatusEnum.Pending;
            startStepInstance.CompleteTime = null;
            startStepInstance.ApprovalComment = null;
            startStepInstance.CurrentApproverId = null;
            await _stepInstanceRep.UpdateAsync(startStepInstance);

            // 4. 创建发起人待办
            var starterTodo = new WorkflowTodo
            {
                InstanceId = instance.Id,
                InstanceCode = instance.InstanceCode,
                WorkflowCode = instance.WorkflowCode,
                FlowCode = instance.FlowCode,
                StepInstanceId = startStepInstance.Id,
                StepCode = startStepInstance.StepCode,
                Title = $"流程驳回，请重新处理：{instance.InstanceCode}",
                BusinessType = businessInfo.BusinessType,
                BusinessId = businessInfo.BusinessId,
                BusinessModule = businessInfo.BusinessModule,
                TodoType = "todo",
                TodoUserId = instance.StarterId,
                TodoUserName = instance.StarterName ?? "发起人",
                StarterId = instance.StarterId,
                StarterName = instance.StarterName,
                Priority = 1,
                Status = 0
            };
            await _todoRep.InsertAsync(starterTodo);
            await _notificationService.SendTodoCreatedNotificationsAsync(instance, startStepInstance, [starterTodo]);

            // 5. 确保实例状态为运行中
            await EnsureInstanceRunningAsync(instance);

            // 6. 记录驳回日志
            await _logRep.InsertAsync(new WorkflowExecutionLog
            {
                InstanceId = instance.Id,
                InstanceCode = instance.InstanceCode,
                StepId = startStepInstance.Id,
                StepCode = startStepInstance.StepCode,
                FlowId = instance.FlowId,
                FlowCode = instance.FlowCode,
                DefinitionId = instance.DefinitionId,
                WorkflowCode = instance.WorkflowCode,
                ActionType = "reject",
                OperatorId = operatorId,
                OperatorName = operatorName,
                ActionContent = $"驳回回退到发起节点：{startStepInstance.StepName}；驳回节点：{currentStepInstance.StepName}；审批意见：{comment ?? "无"}",
                Result = "success"
            });

            // 7. 发布 WorkflowCore 驳回事件
            await PublishRejectEventsAsync(instance, new List<string> { startStepInstance.StepCode }, comment);
        }
        catch
        {
            await TerminateWorkflowAsync(instance);
            throw;
        }
    }

    #endregion 公共方法

    #region 查找节点

    /// <summary>
    /// 查找上一个目标步骤编码列表
    /// </summary>
    private async Task<(List<string> TargetStepCodes, WorkflowCoreDslDefinition? DslDefinition)> FindPreviousTargetStepCodesAsync(
        WorkflowInstance instance,
        WorkflowStepInstance currentStepInstance)
    {
        var targetStepCodes = new List<string>();

        var definition = await _definitionRep.GetFirstAsync(d => d.Id == instance.DefinitionId);
        if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
            return (targetStepCodes, null);

        var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
        if (dslDefinition == null)
            return (targetStepCodes, null);

        // 优先使用 ParentStepCode
        var previousStepCode = currentStepInstance.ParentStepCode;

        // 如果没有 ParentStepCode，从 DSL 中查找
        if (string.IsNullOrWhiteSpace(previousStepCode))
        {
            var currentNode = dslDefinition.Nodes.FirstOrDefault(n =>
                n.Id == currentStepInstance.StepCode || n.Code == currentStepInstance.StepCode);

            if (currentNode != null)
            {
                previousStepCode = FindPreviousUserTaskNode(dslDefinition, currentNode.Id, new HashSet<string>());
            }
        }

        if (string.IsNullOrWhiteSpace(previousStepCode))
            return (targetStepCodes, dslDefinition);

        // 检查是否是网关节点
        var parentNode = dslDefinition.Nodes.FirstOrDefault(n => n.Id == previousStepCode || n.Code == previousStepCode);

        if (parentNode?.Type == WorkflowDslNodeType.Gateway)
        {
            targetStepCodes = await GetGatewaySourceNodesAsync(instance, dslDefinition, parentNode, previousStepCode);
        }
        else
        {
            targetStepCodes.Add(previousStepCode);
        }

        return (targetStepCodes, dslDefinition);
    }

    /// <summary>
    /// 获取网关的源节点列表（支持并行网关和条件网关）
    /// </summary>
    private async Task<List<string>> GetGatewaySourceNodesAsync(
        WorkflowInstance instance,
        WorkflowCoreDslDefinition dslDefinition,
        WorkflowDslNode gatewayNode,
        string previousStepCode)
    {
        var targetStepCodes = new List<string>();

        var gatewayOutEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == gatewayNode.Id).ToList();
        var hasCondition = gatewayOutEdges?.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)) ?? false;

        // 获取指向网关节点的所有入边
        var incomingEdges = dslDefinition.Edges?
            .Where(e => e.TargetNodeId == gatewayNode.Id)
            .ToList() ?? new List<WorkflowDslEdge>();

        _logger.LogInformation("[WorkflowReject] 获取网关源节点 - GatewayId: {GatewayId}, 是条件网关: {IsCondition}, 入边数: {InEdgeCount}",
            gatewayNode.Id, hasCondition, incomingEdges.Count);

        if (hasCondition)
        {
            // 条件网关：只回退到实际执行过的分支
            foreach (var edge in incomingEdges)
            {
                var sourceNode = dslDefinition.Nodes.FirstOrDefault(n => n.Id == edge.SourceNodeId);
                if (sourceNode == null)
                    continue;

                // 递归查找分支中已执行的用户任务节点
                var executedUserTasks = await FindExecutedUserTasksInBranchAsync(instance, dslDefinition, edge.SourceNodeId, new HashSet<string>());
                targetStepCodes.AddRange(executedUserTasks);
            }
        }
        else
        {
            // 并行网关：回退到所有已执行的并行分支的最后一个用户任务节点
            foreach (var edge in incomingEdges)
            {
                var sourceNode = dslDefinition.Nodes.FirstOrDefault(n => n.Id == edge.SourceNodeId);
                if (sourceNode == null)
                    continue;

                // 对于并行网关，需要找到每个分支中已执行的最后一个用户任务节点
                var branchLastUserTask = await FindLastExecutedUserTaskInBranchAsync(instance, dslDefinition, edge.SourceNodeId, new HashSet<string>());
                if (!string.IsNullOrWhiteSpace(branchLastUserTask))
                {
                    targetStepCodes.Add(branchLastUserTask);
                }
                else
                {
                    // 如果分支中没有用户任务节点，尝试查找分支中的其他节点
                    var executedUserTasks = await FindExecutedUserTasksInBranchAsync(instance, dslDefinition, edge.SourceNodeId, new HashSet<string>());
                    targetStepCodes.AddRange(executedUserTasks);
                }
            }
        }

        var distinctCodes = targetStepCodes.Distinct().ToList();
        _logger.LogInformation("[WorkflowReject] 网关源节点列表 - GatewayId: {GatewayId}, 节点数: {Count}, 节点: {Nodes}",
            gatewayNode.Id, distinctCodes.Count, string.Join(", ", distinctCodes));

        return distinctCodes;
    }

    /// <summary>
    /// 递归查找分支中已执行的用户任务节点
    /// </summary>
    private async Task<List<string>> FindExecutedUserTasksInBranchAsync(
        WorkflowInstance instance,
        WorkflowCoreDslDefinition dslDefinition,
        string nodeId,
        HashSet<string> visited)
    {
        var result = new List<string>();

        if (visited.Contains(nodeId) || dslDefinition.Edges == null || dslDefinition.Nodes == null)
            return result;

        visited.Add(nodeId);

        var node = dslDefinition.Nodes.FirstOrDefault(n => n.Id == nodeId);
        if (node == null)
            return result;

        // 如果是用户任务节点，检查是否已执行
        if (node.Type == WorkflowDslNodeType.UserTask)
        {
            var sourceCode = node.Code ?? node.Id;
            var stepInstanceExists = await _stepInstanceRep.IsAnyAsync(s =>
                s.InstanceId == instance.Id &&
                s.StepCode == sourceCode &&
                s.IsDelete == false);

            if (stepInstanceExists)
                result.Add(sourceCode);
        }

        // 继续向上查找（通过入边）
        var incomingEdges = dslDefinition.Edges.Where(e => e.TargetNodeId == nodeId).ToList();
        foreach (var edge in incomingEdges)
        {
            var nestedResult = await FindExecutedUserTasksInBranchAsync(instance, dslDefinition, edge.SourceNodeId, visited);
            result.AddRange(nestedResult);
        }

        return result;
    }

    /// <summary>
    /// 查找分支中已执行的最后一个用户任务节点（用于并行网关回退）
    /// </summary>
    private async Task<string?> FindLastExecutedUserTaskInBranchAsync(
        WorkflowInstance instance,
        WorkflowCoreDslDefinition dslDefinition,
        string nodeId,
        HashSet<string> visited)
    {
        if (visited.Contains(nodeId) || dslDefinition.Edges == null || dslDefinition.Nodes == null)
            return null;

        visited.Add(nodeId);

        var node = dslDefinition.Nodes.FirstOrDefault(n => n.Id == nodeId);
        if (node == null)
            return null;

        // 如果是用户任务节点，检查是否已执行
        if (node.Type == WorkflowDslNodeType.UserTask)
        {
            var sourceCode = node.Code ?? node.Id;
            var stepInstanceExists = await _stepInstanceRep.IsAnyAsync(s =>
                s.InstanceId == instance.Id &&
                s.StepCode == sourceCode &&
                s.IsDelete == false);

            if (stepInstanceExists)
                return sourceCode;
        }

        // 继续向上查找（通过入边），找到最后一个已执行的用户任务节点
        var incomingEdges = dslDefinition.Edges.Where(e => e.TargetNodeId == nodeId).ToList();
        string? lastUserTask = null;
        foreach (var edge in incomingEdges)
        {
            var nestedResult = await FindLastExecutedUserTaskInBranchAsync(instance, dslDefinition, edge.SourceNodeId, visited);
            if (!string.IsNullOrWhiteSpace(nestedResult))
            {
                lastUserTask = nestedResult;
            }
        }

        return lastUserTask;
    }

    /// <summary>
    /// 查找发起节点步骤实例
    /// </summary>
    private async Task<WorkflowStepInstance?> FindStarterStepInstanceAsync(WorkflowInstance instance)
    {
        var definition = await _definitionRep.GetByIdAsync(instance.DefinitionId);
        if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
            return null;

        var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
        var startNode = dslDefinition?.Nodes?.FirstOrDefault(n => n.Type == WorkflowDslNodeType.Start);

        if (startNode != null)
        {
            var startStepInstance = await _stepInstanceRep.GetFirstAsync(s =>
                s.InstanceId == instance.Id &&
                (s.StepCode == startNode.Code || s.StepCode == startNode.Id) &&
                s.IsDelete == false);

            if (startStepInstance != null)
                return startStepInstance;
        }

        // 回退到第一个步骤实例
        return await _stepInstanceRep.AsQueryable()
            .Where(s => s.InstanceId == instance.Id && s.IsDelete == false)
            .OrderBy(s => s.Sort)
            .FirstAsync();
    }

    /// <summary>
    /// 递归查找上一个用户任务节点
    /// </summary>
    private string? FindPreviousUserTaskNode(WorkflowCoreDslDefinition dslDefinition, string currentNodeId, HashSet<string> visitedNodes)
    {
        if (visitedNodes.Contains(currentNodeId))
            return null;

        visitedNodes.Add(currentNodeId);

        var incomingEdge = dslDefinition.Edges?.FirstOrDefault(e => e.TargetNodeId == currentNodeId);
        if (incomingEdge == null)
            return null;

        var parentNode = dslDefinition.Nodes?.FirstOrDefault(n => n.Id == incomingEdge.SourceNodeId);
        if (parentNode == null)
            return null;

        return parentNode.Type switch
        {
            WorkflowDslNodeType.Start => null,
            WorkflowDslNodeType.UserTask => parentNode.Code ?? parentNode.Id,
            WorkflowDslNodeType.Gateway => parentNode.Id, // 返回网关ID，让上层处理
            _ => FindPreviousUserTaskNode(dslDefinition, parentNode.Id, visitedNodes)
        };
    }

    #endregion 查找节点

    #region 待办处理

    /// <summary>
    /// 业务信息
    /// </summary>
    private record BusinessInfo(string? BusinessType, long? BusinessId, string? BusinessModule);

    /// <summary>
    /// 取消待处理的待办任务
    /// </summary>
    private async Task<BusinessInfo> CancelPendingTodosAsync(long instanceId, long currentStepInstanceId, string? comment)
    {
        var allTodos = await _todoRep.GetListAsync(t =>
            t.InstanceId == instanceId &&
            t.Status == 0 &&
            t.IsDelete == false);

        var firstTodo = allTodos.FirstOrDefault();
        var businessInfo = new BusinessInfo(firstTodo?.BusinessType, firstTodo?.BusinessId, firstTodo?.BusinessModule);

        var now = DateTime.Now;
        foreach (var todo in allTodos)
        {
            todo.Status = todo.StepInstanceId == currentStepInstanceId ? 2 : 1; // 2-拒绝, 1-已处理
            todo.HandleTime = now;
            todo.HandleComment = $"因驳回而取消：{comment}";
            await _todoRep.UpdateAsync(todo);
        }

        return businessInfo;
    }

    /// <summary>
    /// 重置步骤并创建待办
    /// </summary>
    private async Task ResetStepAndCreateTodosAsync(WorkflowInstance instance, string targetStepCode, BusinessInfo businessInfo)
    {
        var stepInstance = await _stepInstanceRep.GetFirstAsync(s =>
            s.InstanceId == instance.Id &&
            s.StepCode == targetStepCode &&
            s.IsDelete == false);

        if (stepInstance == null)
            return;

        // 重置步骤状态
        stepInstance.Status = (int)WorkflowStepStatusEnum.Pending;
        stepInstance.CompleteTime = null;
        stepInstance.ApprovalComment = null;
        stepInstance.CurrentApproverId = null;
        await _stepInstanceRep.UpdateAsync(stepInstance);

        // 获取审批人列表（重新查询角色/部门的当前成员）
        var approverIds = await GetApproverIdsAsync(instance.Id, stepInstance, instance);
        if (approverIds.Count == 0)
            return;

        // 批量获取审批人名称
        var approverNamesDict = await WorkflowUserHelper.GetUserNamesByIdsAsync(approverIds.ToList());

        // 批量创建待办
        var newTodos = approverIds.Select(approverId => new WorkflowTodo
        {
            InstanceId = instance.Id,
            InstanceCode = instance.InstanceCode,
            WorkflowCode = instance.WorkflowCode,
            FlowCode = instance.FlowCode,
            StepInstanceId = stepInstance.Id,
            StepCode = stepInstance.StepCode,
            Title = $"审批：{stepInstance.StepName}（驳回重审）",
            BusinessType = businessInfo.BusinessType,
            BusinessId = businessInfo.BusinessId,
            BusinessModule = businessInfo.BusinessModule,
            TodoType = "todo",
            TodoUserId = approverId,
            TodoUserName = approverNamesDict.GetValueOrDefault(approverId) ?? $"用户{approverId}",
            StarterId = instance.StarterId,
            StarterName = instance.StarterName,
            Priority = 1,
            Status = 0
        }).ToList();

        if (newTodos.Count > 0)
        {
            await _todoRep.InsertRangeAsync(newTodos);
            await _notificationService.SendTodoCreatedNotificationsAsync(instance, stepInstance, newTodos);
        }
    }

    /// <summary>
    /// 获取审批人ID列表（重新查询，不使用历史数据）
    /// 驳回回退后应该重新查询角色/部门的当前成员，而不是使用历史保存的审批人ID
    /// 参考 WorkflowTodoService.GetApproverIdsAsync 的实现
    /// </summary>
    private async Task<HashSet<long>> GetApproverIdsAsync(long instanceId, WorkflowStepInstance stepInstance, WorkflowInstance instance)
    {
        var approverIds = new HashSet<long>();
        var approverType = stepInstance.ApproverType;
        var approverScope = stepInstance.ApproverScope;

        var typeLower = approverType?.ToLower();
        if (string.IsNullOrWhiteSpace(typeLower))
        {
            _logger.LogWarning("[WorkflowReject] 步骤实例未配置审批人信息 - StepInstanceId: {StepInstanceId}, ApproverType: {ApproverType}, ApproverScope: {ApproverScope}",
                stepInstance.Id, approverType, approverScope);
            return approverIds;
        }

        // 对于需要审批范围的类型，继续校验 approverScope；
        // 对于 orgparent（提交人上级部门）等不依赖 scope 的类型，则允许 scope 为空。
        if (string.IsNullOrWhiteSpace(approverScope) && typeLower is not ("orgparent" or "上级部门"))
        {
            _logger.LogWarning("[WorkflowReject] 步骤实例未配置审批范围 - StepInstanceId: {StepInstanceId}, ApproverType: {ApproverType}, ApproverScope: {ApproverScope}",
                stepInstance.Id, approverType, approverScope);
            return approverIds;
        }

        _logger.LogInformation("[WorkflowReject] 重新查询审批人 - StepInstanceId: {StepInstanceId}, ApproverType: {ApproverType}, ApproverScope: {ApproverScope}",
            stepInstance.Id, approverType, approverScope);

        try
        {
            // 重新查询审批人，参考 WorkflowTodoService.GetApproverIdsAsync 的实现
            switch (typeLower)
            {
                case "user":
                case "指定用户":
                    var userIds = approverScope.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(item =>
                        {
                            var trimmed = item.Trim();
                            if (trimmed.StartsWith("user:", StringComparison.OrdinalIgnoreCase))
                            {
                                trimmed = trimmed.Substring(5);
                            }
                            return long.TryParse(trimmed, out var uid) ? uid : (long?)null;
                        })
                        .Where(id => id.HasValue)
                        .Select(id => id!.Value)
                        .ToList();
                    foreach (var userId in userIds)
                    {
                        approverIds.Add(userId);
                    }
                    break;

                case "role":
                case "指定角色":
                    var roleItems = approverScope.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(item =>
                        {
                            var trimmed = item.Trim();
                            if (trimmed.StartsWith("role:", StringComparison.OrdinalIgnoreCase))
                            {
                                trimmed = trimmed.Substring(5);
                            }
                            return trimmed;
                        })
                        .ToList();

                    foreach (var roleItem in roleItems)
                    {
                        long? roleId = null;
                        if (long.TryParse(roleItem, out var rid))
                        {
                            roleId = rid;
                        }
                        else
                        {
                            var role = await _roleRep.GetFirstAsync(r => r.Code == roleItem);
                            if (role != null)
                                roleId = role.Id;
                        }

                        if (roleId.HasValue)
                        {
                            var roleUserIds = await _userRoleService.GetUserIdList(roleId.Value);
                            foreach (var userId in roleUserIds)
                            {
                                approverIds.Add(userId);
                            }
                        }
                    }
                    break;

                case "dept":
                case "指定部门":
                case "org":
                    var deptItems = approverScope.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(item =>
                        {
                            var trimmed = item.Trim();
                            if (trimmed.StartsWith("dept:", StringComparison.OrdinalIgnoreCase))
                            {
                                trimmed = trimmed.Substring(5);
                            }
                            return trimmed;
                        })
                        .ToList();

                    foreach (var deptItem in deptItems)
                    {
                        long? deptId = null;
                        if (long.TryParse(deptItem, out var did))
                        {
                            var deptById = await _orgRep.GetFirstAsync(o => o.Id == did);
                            if (deptById != null)
                            {
                                deptId = did;
                            }
                            else
                            {
                                var deptByCode = await _orgRep.GetFirstAsync(o => o.Code == deptItem);
                                if (deptByCode != null)
                                {
                                    deptId = deptByCode.Id;
                                }
                            }
                        }
                        else
                        {
                            var dept = await _orgRep.GetFirstAsync(o => o.Code == deptItem);
                            if (dept != null)
                                deptId = dept.Id;
                        }

                        if (deptId.HasValue)
                        {
                            // 获取部门及其子部门的所有用户
                            var childOrgIds = await _orgService.GetChildIdListWithSelfById(deptId.Value);
                            var userIdList = await _userRep.AsQueryable()
                                .Where(u => childOrgIds.Contains(u.OrgId) && u.IsDelete == false)
                                .Select(u => u.Id)
                                .ToListAsync();
                            foreach (var userId in userIdList)
                            {
                                approverIds.Add(userId);
                            }
                        }
                    }
                    break;

                case "orgparent":
                case "上级部门":
                    var starter = await _userRep.GetByIdAsync(instance.StarterId);
                    if (starter != null && starter.OrgId > 0)
                    {
                        var starterOrg = await _orgRep.GetByIdAsync(starter.OrgId);
                        if (starterOrg != null && starterOrg.Pid > 0)
                        {
                            var parentOrgUsers = await _userRep.AsQueryable()
                                .Where(u => u.OrgId == starterOrg.Pid && u.IsDelete == false)
                                .Select(u => u.Id)
                                .ToListAsync();
                            foreach (var userId in parentOrgUsers)
                            {
                                approverIds.Add(userId);
                            }
                        }
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WorkflowReject] 重新查询审批人失败 - StepInstanceId: {StepInstanceId}, ApproverType: {ApproverType}, ApproverScope: {ApproverScope}",
                stepInstance.Id, approverType, approverScope);
        }

        _logger.LogInformation("[WorkflowReject] 重新查询审批人完成 - StepInstanceId: {StepInstanceId}, 审批人数量: {Count}, 审批人ID: {Ids}",
            stepInstance.Id, approverIds.Count, string.Join(", ", approverIds));

        return approverIds;
    }

    #endregion 待办处理

    #region 状态更新

    /// <summary>
    /// 取消后续步骤实例的状态
    /// </summary>
    private async Task CancelSubsequentStepInstancesAsync(long instanceId, string currentStepCode, WorkflowCoreDslDefinition? dslDefinition)
    {
        if (dslDefinition == null || dslDefinition.Nodes == null || dslDefinition.Edges == null)
            return;

        // 查找当前节点之后的所有节点
        var subsequentNodeCodes = FindSubsequentNodeCodes(dslDefinition, currentStepCode);

        if (subsequentNodeCodes.Count == 0)
            return;

        // 更新后续步骤实例的状态
        var subsequentStepInstances = await _stepInstanceRep.GetListAsync(s =>
            s.InstanceId == instanceId &&
            subsequentNodeCodes.Contains(s.StepCode) &&
            s.Status != (int)WorkflowStepStatusEnum.Rejected &&
            s.IsDelete == false);

        foreach (var stepInstance in subsequentStepInstances)
        {
            // 如果步骤已完成，重置为待处理；如果待处理，保持不变
            if (stepInstance.Status == (int)WorkflowStepStatusEnum.Completed)
            {
                stepInstance.Status = (int)WorkflowStepStatusEnum.Pending;
                stepInstance.CompleteTime = null;
                stepInstance.ApprovalComment = null;
                stepInstance.CurrentApproverId = null;
                await _stepInstanceRep.UpdateAsync(stepInstance);
            }
        }
    }

    /// <summary>
    /// 查找后续节点编码列表（BFS遍历）
    /// </summary>
    private List<string> FindSubsequentNodeCodes(WorkflowCoreDslDefinition dslDefinition, string currentNodeCode)
    {
        var result = new List<string>();
        var visited = new HashSet<string>();
        var queue = new Queue<string>();

        // 找到当前节点
        var currentNode = dslDefinition.Nodes?.FirstOrDefault(n =>
            n.Code == currentNodeCode || n.Id == currentNodeCode);

        if (currentNode == null)
            return result;

        // 从当前节点的出边开始遍历
        var outgoingEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == currentNode.Id).ToList();
        if (outgoingEdges == null)
            return result;

        foreach (var edge in outgoingEdges)
        {
            queue.Enqueue(edge.TargetNodeId);
        }

        // BFS遍历后续节点
        while (queue.Count > 0)
        {
            var nodeId = queue.Dequeue();
            if (visited.Contains(nodeId))
                continue;

            visited.Add(nodeId);

            var node = dslDefinition.Nodes?.FirstOrDefault(n => n.Id == nodeId);
            if (node == null)
                continue;

            // 如果是用户任务节点，添加到结果列表
            if (node.Type == WorkflowDslNodeType.UserTask)
            {
                var nodeCode = node.Code ?? node.Id;
                if (!result.Contains(nodeCode))
                {
                    result.Add(nodeCode);
                }
            }

            // 继续遍历后续节点（跳过结束节点）
            if (node.Type != WorkflowDslNodeType.End)
            {
                var nextEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == nodeId).ToList();
                if (nextEdges != null)
                {
                    foreach (var nextEdge in nextEdges)
                    {
                        if (!visited.Contains(nextEdge.TargetNodeId))
                        {
                            queue.Enqueue(nextEdge.TargetNodeId);
                        }
                    }
                }
            }
        }

        return result;
    }

    /// <summary>
    /// 同步 WorkflowCore 实例状态
    /// </summary>
    private async Task SyncWorkflowCoreStateAsync(WorkflowInstance instance)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(instance.WorkflowCoreInstanceId))
                return;

            // 确保 WorkflowCore 实例处于运行状态
            // 如果实例被暂停，尝试恢复
            var workflowInstance = await _persistenceProvider.GetWorkflowInstance(instance.WorkflowCoreInstanceId);
            if (workflowInstance != null && workflowInstance.Status == WorkflowStatus.Suspended)
            {
                await _workflowCoreService.ResumeWorkflowAsync(instance.InstanceCode);
                _logger.LogInformation("恢复 WorkflowCore 实例状态 - InstanceCode: {InstanceCode}", instance.InstanceCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "同步 WorkflowCore 实例状态失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
            // 不抛出异常，避免影响主流程
        }
    }

    /// <summary>
    /// 终止工作流
    /// </summary>
    private async Task TerminateWorkflowAsync(WorkflowInstance instance)
    {
        instance.Status = (int)WorkflowStatusEnum.Terminated;
        instance.CompleteTime = DateTime.Now;
        await _instanceRep.UpdateAsync(instance);

        try
        {
            await _workflowCoreService.TerminateWorkflowAsync(instance.InstanceCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "终止 WorkflowCore 实例失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
        }
    }

    /// <summary>
    /// 确保实例状态为运行中
    /// </summary>
    private async Task EnsureInstanceRunningAsync(WorkflowInstance instance)
    {
        if (instance.Status != (int)WorkflowStatusEnum.Running)
        {
            instance.Status = (int)WorkflowStatusEnum.Running;
            instance.CompleteTime = null;
            await _instanceRep.UpdateAsync(instance);
        }
    }

    #endregion 状态更新

    #region 日志记录

    /// <summary>
    /// 记录驳回日志
    /// </summary>
    private async Task LogRejectAsync(
        WorkflowInstance instance,
        WorkflowStepInstance currentStepInstance,
        List<string> targetStepCodes,
        long operatorId,
        string operatorName,
        string? comment)
    {
        var rejectNodeNames = string.Join("、", targetStepCodes);
        await _logRep.InsertAsync(new WorkflowExecutionLog
        {
            InstanceId = instance.Id,
            InstanceCode = instance.InstanceCode,
            StepId = currentStepInstance.Id,
            StepCode = currentStepInstance.StepCode,
            FlowId = instance.FlowId,
            FlowCode = instance.FlowCode,
            DefinitionId = instance.DefinitionId,
            WorkflowCode = instance.WorkflowCode,
            ActionType = "reject",
            OperatorId = operatorId,
            OperatorName = operatorName,
            ActionContent = $"驳回回退到节点：{rejectNodeNames}；驳回节点：{currentStepInstance.StepName}；审批意见：{comment ?? "无"}",
            Result = "success"
        });
    }

    #endregion 日志记录

    #region WorkflowCore 事件发布

    /// <summary>
    /// 发布驳回事件到 WorkflowCore
    /// </summary>
    private async Task PublishRejectEventsAsync(WorkflowInstance instance, List<string> targetStepCodes, string? comment)
    {
        if (string.IsNullOrWhiteSpace(instance.WorkflowCoreInstanceId))
            return;

        try
        {
            var workflowInstance = await _persistenceProvider.GetWorkflowInstance(instance.WorkflowCoreInstanceId);
            if (workflowInstance?.ExecutionPointers == null)
                return;

            // 查找等待事件的执行指针
            var waitingPointers = FindWaitingPointers(workflowInstance);

            if (waitingPointers.Count > 0)
            {
                // 使用等待的 EventKey 发布事件
                await PublishEventsWithWaitingKeyAsync(instance, targetStepCodes, waitingPointers, comment);
            }
            else
            {
                // 直接使用目标节点的 EventKey 发布事件
                await PublishEventsWithTargetKeyAsync(instance, targetStepCodes, comment);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取工作流实例执行指针信息失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
        }
    }

    /// <summary>
    /// 查找等待事件的执行指针
    /// </summary>
    private List<ExecutionPointer> FindWaitingPointers(WorkflowCore.Models.WorkflowInstance workflowInstance)
    {
        // 查找等待 StepComplete 事件的执行指针
        var waitingPointers = workflowInstance.ExecutionPointers
            .Where(ep => ep.Status == PointerStatus.WaitingForEvent &&
                        ep.EventName == "StepComplete" &&
                        !string.IsNullOrWhiteSpace(ep.EventKey))
            .ToList();

        // 如果没有，查找等待 WorkflowComplete 事件的执行指针
        if (waitingPointers.Count == 0)
        {
            waitingPointers = workflowInstance.ExecutionPointers
                .Where(ep => ep.Status == PointerStatus.WaitingForEvent &&
                            ep.EventName == "WorkflowComplete" &&
                            !string.IsNullOrWhiteSpace(ep.EventKey) &&
                            ep.EventKey.Contains("END"))
                .ToList();
        }

        return waitingPointers;
    }

    /// <summary>
    /// 使用等待的 EventKey 发布事件
    /// </summary>
    private async Task PublishEventsWithWaitingKeyAsync(
        WorkflowInstance instance,
        List<string> targetStepCodes,
        List<ExecutionPointer> waitingPointers,
        string? comment)
    {
        // 只使用第一个等待的 EventKey，避免重复发布
        var waitingEventKey = waitingPointers.First().EventKey;

        foreach (var targetStepCode in targetStepCodes)
        {
            await PublishRejectEventAsync(instance, targetStepCode, waitingEventKey, comment);
        }
    }

    /// <summary>
    /// 使用目标节点的 EventKey 发布事件
    /// </summary>
    private async Task PublishEventsWithTargetKeyAsync(
        WorkflowInstance instance,
        List<string> targetStepCodes,
        string? comment)
    {
        foreach (var targetStepCode in targetStepCodes)
        {
            var targetEventKey = WorkflowEventKeyHelper.Build(instance.InstanceCode, targetStepCode);
            await PublishRejectEventAsync(instance, targetStepCode, targetEventKey, comment);
        }
    }

    /// <summary>
    /// 发布单个驳回事件
    /// </summary>
    private async Task PublishRejectEventAsync(
        WorkflowInstance instance,
        string targetStepCode,
        string eventKey,
        string? comment)
    {
        try
        {
            var targetEventKey = WorkflowEventKeyHelper.Build(instance.InstanceCode, targetStepCode);

            await _workflowCoreService.PublishEventAsync(
                instance.InstanceCode,
                "StepComplete",
                eventKey,
                new
                {
                    StepCode = targetStepCode,
                    Action = "reject_reset",
                    Comment = comment,
                    TargetEventKey = targetEventKey
                });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "发布驳回重置事件失败 - InstanceCode: {InstanceCode}, StepCode: {StepCode}",
                instance.InstanceCode, targetStepCode);
        }
    }

    #endregion WorkflowCore 事件发布
}