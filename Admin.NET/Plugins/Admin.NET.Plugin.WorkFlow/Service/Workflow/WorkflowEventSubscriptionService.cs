// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WorkflowCore.Interface;
using WorkflowCore.Models;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// WorkflowCore 事件订阅服务
/// 保留 WorkflowCore 原生事件处理能力；当前运行路径主要由 WorkflowUserTaskStep 直接驱动待办创建。
/// </summary>
/// <remarks>
/// WorkflowCore 3.17.0 的原生事件 API 与早期版本不同，插件当前不依赖这里的主动订阅完成核心流转。
/// </remarks>
public class WorkflowEventSubscriptionService : ISingleton
{
    private readonly IWorkflowHost _workflowHost;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<WorkflowEventSubscriptionService> _logger;

    public WorkflowEventSubscriptionService(
        IWorkflowHost workflowHost,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<WorkflowEventSubscriptionService> logger)
    {
        _workflowHost = workflowHost;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// 订阅工作流事件
    /// </summary>
    /// <remarks>
    /// 核心待办创建通过 WorkflowUserTaskStep 和 Furion 事件总线完成；这里仅作为扩展点保留。
    /// </remarks>
    public void Subscribe()
    {
        _logger.LogDebug("[WorkflowEventSubscriptionService] 原生事件订阅扩展点已初始化");
    }

    #region 事件处理方法

    /// <summary>
    /// 处理步骤启动事件
    /// </summary>
    public async Task HandleStepStartedAsync(WorkflowInstance workflow, WorkflowStep step, ExecutionPointer pointer)
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var instance = await GetWorkflowInstanceAsync(scope, workflow.Id.ToString());
            if (instance == null) return;

            var definition = await GetWorkflowDefinitionAsync(scope, instance.WorkflowCode);
            if (definition == null) return;

            var dslDefinition = System.Text.Json.JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
            if (dslDefinition == null) return;

            var nodeCode = step.Id.ToString();
            var node = dslDefinition.Nodes.FirstOrDefault(n => n.Code == nodeCode || n.Id == nodeCode);
            if (node?.Type != WorkflowDslNodeType.UserTask) return;

            var stepInstance = await GetOrCreateStepInstanceAsync(scope, instance, nodeCode, node, pointer);
            await CreateTodoTasksAsync(scope, instance, stepInstance, node.Approval);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WorkflowEventSubscriptionService] 处理步骤启动事件失败");
        }
    }

    /// <summary>
    /// 处理步骤完成事件
    /// </summary>
    public async Task HandleStepCompletedAsync(WorkflowInstance workflow, WorkflowStep step)
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var instance = await GetWorkflowInstanceAsync(scope, workflow.Id.ToString());
            if (instance == null) return;

            var nodeCode = step.Id.ToString();
            var stepInstanceRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowStepInstance>>();
            var stepInstance = await stepInstanceRep.GetFirstAsync(s =>
                s.InstanceCode == instance.InstanceCode && s.StepCode == nodeCode);

            if (stepInstance != null)
            {
                stepInstance.Status = (int)WorkflowStepStatusEnum.Completed;
                stepInstance.CompleteTime = DateTime.Now;
                await stepInstanceRep.UpdateAsync(stepInstance);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WorkflowEventSubscriptionService] 处理步骤完成事件失败");
        }
    }

    /// <summary>
    /// 处理步骤错误事件
    /// </summary>
    public async Task HandleStepErrorAsync(WorkflowInstance workflow, WorkflowStep step, Exception exception)
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var instance = await GetWorkflowInstanceAsync(scope, workflow.Id.ToString());
            if (instance == null) return;

            var logRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowExecutionLog>>();
            var errorMessage = exception.ToString();
            await logRep.InsertAsync(new WorkflowExecutionLog
            {
                InstanceCode = instance.InstanceCode,
                ActionType = "error",
                ActionContent = $"步骤执行错误：{exception.Message}",
                Result = "error",
                ErrorMessage = errorMessage.Length > 512 ? errorMessage[..512] : errorMessage
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WorkflowEventSubscriptionService] 处理步骤错误事件失败");
        }
    }

    /// <summary>
    /// 处理工作流完成事件
    /// </summary>
    public async Task HandleWorkflowCompletedAsync(WorkflowInstance workflow)
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var instanceRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<Admin.NET.Plugin.WorkFlow.WorkflowInstance>>();
            var instance = await GetWorkflowInstanceAsync(scope, workflow.Id.ToString());
            if (instance == null) return;

            instance.Status = (int)WorkflowStatusEnum.Completed;
            instance.CompleteTime = DateTime.Now;
            await instanceRep.UpdateAsync(instance);

            var logRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowExecutionLog>>();
            await logRep.InsertAsync(new WorkflowExecutionLog
            {
                InstanceCode = instance.InstanceCode,
                ActionType = "complete",
                ActionContent = "工作流已完成",
                Result = "success"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WorkflowEventSubscriptionService] 处理工作流完成事件失败");
        }
    }

    /// <summary>
    /// 处理工作流终止事件
    /// </summary>
    public async Task HandleWorkflowTerminatedAsync(WorkflowInstance workflow)
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var instanceRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<Admin.NET.Plugin.WorkFlow.WorkflowInstance>>();
            var instance = await GetWorkflowInstanceAsync(scope, workflow.Id.ToString());
            if (instance == null) return;

            instance.Status = (int)WorkflowStatusEnum.Terminated;
            instance.CompleteTime = DateTime.Now;
            await instanceRep.UpdateAsync(instance);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WorkflowEventSubscriptionService] 处理工作流终止事件失败");
        }
    }

    #endregion 事件处理方法

    #region 私有辅助方法

    private async Task<Admin.NET.Plugin.WorkFlow.WorkflowInstance?> GetWorkflowInstanceAsync(IServiceScope scope, string workflowId)
    {
        var instanceRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<Admin.NET.Plugin.WorkFlow.WorkflowInstance>>();
        return await instanceRep.GetFirstAsync(i =>
            i.InstanceCode.Contains(workflowId) || i.InstanceCode == workflowId);
    }

    private async Task<WorkflowDefinition?> GetWorkflowDefinitionAsync(IServiceScope scope, string workflowCode)
    {
        var definitionRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowDefinition>>();
        var definition = await definitionRep.GetFirstAsync(d => d.WorkflowCode == workflowCode && d.IsLatest == true);
        return definition?.DefinitionJson != null ? definition : null;
    }

    private async Task<WorkflowStepInstance> GetOrCreateStepInstanceAsync(
        IServiceScope scope,
        Admin.NET.Plugin.WorkFlow.WorkflowInstance instance,
        string nodeCode,
        WorkflowDslNode node,
        ExecutionPointer pointer)
    {
        var stepInstanceRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowStepInstance>>();
        var stepInstance = await stepInstanceRep.GetFirstAsync(s =>
            s.InstanceCode == instance.InstanceCode && s.StepCode == nodeCode);

        if (stepInstance == null)
        {
            stepInstance = new WorkflowStepInstance
            {
                InstanceId = instance.Id,
                InstanceCode = instance.InstanceCode,
                StepId = pointer.StepId,
                StepCode = nodeCode,
                StepName = node.Name ?? nodeCode,
                StepType = "UserTask",
                Status = (int)WorkflowStepStatusEnum.Running,
                StartTime = DateTime.Now,
                ApprovalMode = node.Approval?.Mode,
                ApproverType = node.Approval?.ApproverType,
                ApproverScope = node.Approval?.ApproverScope
            };
            stepInstance.Id = await stepInstanceRep.AsInsertable(stepInstance).ExecuteReturnSnowflakeIdAsync();
        }
        else
        {
            stepInstance.Status = (int)WorkflowStepStatusEnum.Running;
            stepInstance.StartTime = DateTime.Now;
            stepInstance.ApprovalMode ??= node.Approval?.Mode;
            stepInstance.ApproverType ??= node.Approval?.ApproverType;
            stepInstance.ApproverScope ??= node.Approval?.ApproverScope;
            await stepInstanceRep.UpdateAsync(stepInstance);
        }

        return stepInstance;
    }

    private async Task CreateTodoTasksAsync(
        IServiceScope scope,
        Admin.NET.Plugin.WorkFlow.WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowDslApprovalStrategy? approval)
    {
        var approverType = stepInstance.ApproverType ?? approval?.ApproverType;
        var approverScope = stepInstance.ApproverScope ?? approval?.ApproverScope;

        var approverIds = await GetApproverIdsAsync(scope, approverType, approverScope, instance);
        if (approverIds.Count == 0)
        {
            _logger.LogWarning("[WorkflowEventSubscriptionService] 步骤 {StepName} 未找到审批人（类型：{Type}，范围：{Scope}）",
                stepInstance.StepName, approverType, approverScope);
            return;
        }

        // 保存审批人ID到步骤实例
        stepInstance.ApproverIds = string.Join(",", approverIds);
        var stepInstanceRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowStepInstance>>();
        await stepInstanceRep.UpdateAsync(stepInstance);

        // 创建待办任务
        var todoRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowTodo>>();
        var existingTodos = await todoRep.GetListAsync(t =>
            t.InstanceId == instance.Id &&
            t.StepInstanceId == stepInstance.Id &&
            approverIds.Contains(t.TodoUserId) &&
            t.Status == 0);
        var existingUserIds = existingTodos.Select(t => t.TodoUserId).ToHashSet();

        var approverNames = await WorkflowUserHelper.GetUserNamesByIdsAsync(approverIds);
        var newTodos = approverIds
            .Where(id => !existingUserIds.Contains(id))
            .Select(id => new WorkflowTodo
            {
                InstanceId = instance.Id,
                InstanceCode = instance.InstanceCode,
                WorkflowCode = instance.WorkflowCode,
                FlowCode = instance.FlowCode,
                StepInstanceId = stepInstance.Id,
                StepCode = stepInstance.StepCode,
                Title = $"审批：{stepInstance.StepName}",
                TodoType = "todo",
                TodoUserId = id,
                TodoUserName = approverNames.GetValueOrDefault(id, $"用户{id}"),
                StarterId = instance.StarterId,
                StarterName = instance.StarterName,
                Priority = 2,
                Status = 0,
                Deadline = stepInstance.ExpectedCompleteTime
            })
            .ToList();

        if (newTodos.Count > 0)
        {
            await todoRep.InsertRangeAsync(newTodos);
            var notificationService = scope.ServiceProvider.GetRequiredService<WorkflowNotificationService>();
            await notificationService.SendTodoCreatedNotificationsAsync(instance, stepInstance, newTodos);
        }
    }

    private async Task<List<long>> GetApproverIdsAsync(
        IServiceScope scope,
        string? approverType,
        string? approverScope,
        WorkflowInstance instance)
    {
        if (string.IsNullOrWhiteSpace(approverType) || string.IsNullOrWhiteSpace(approverScope))
            return new List<long>();

        var approverIds = new List<long>();

        try
        {
            var type = approverType.ToLower();

            if (type is "user" or "指定成员")
            {
                approverIds.AddRange(ParseIds(approverScope));
            }
            else if (type is "role" or "指定角色")
            {
                // 解析角色范围，支持 role:code 或 role:id 格式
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

                var roleRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<SysRole>>();
                var userRoleService = scope.ServiceProvider.GetRequiredService<SysUserRoleService>();

                foreach (var roleItem in roleItems)
                {
                    long? roleId = null;
                    // 先尝试解析为数字ID
                    if (long.TryParse(roleItem, out var rid))
                    {
                        roleId = rid;
                    }
                    else
                    {
                        // 否则尝试通过Code查找角色
                        var role = await roleRep.GetFirstAsync(r => r.Code == roleItem);
                        if (role != null)
                            roleId = role.Id;
                    }

                    if (roleId.HasValue)
                    {
                        approverIds.AddRange(await userRoleService.GetUserIdList(roleId.Value));
                    }
                }
            }
            else if (type is "dept" or "指定部门" or "org")
            {
                // 解析部门范围，支持 dept:code 或 dept:id 格式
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

                var orgRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<SysOrg>>();
                var userRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<SysUser>>();
                var orgService = scope.ServiceProvider.GetRequiredService<SysOrgService>();

                foreach (var deptItem in deptItems)
                {
                    long? deptId = null;
                    // 先尝试解析为数字ID，如果解析成功，先验证ID是否存在
                    if (long.TryParse(deptItem, out var did))
                    {
                        // 先尝试通过ID查找
                        var deptById = await orgRep.GetFirstAsync(o => o.Id == did);
                        if (deptById != null)
                        {
                            deptId = did;
                        }
                        else
                        {
                            // ID不存在，尝试作为Code查找（可能前端保存的是纯数字的Code）
                            var deptByCode = await orgRep.GetFirstAsync(o => o.Code == deptItem);
                            if (deptByCode != null)
                            {
                                deptId = deptByCode.Id;
                            }
                        }
                    }
                    else
                    {
                        // 不是数字，直接通过Code查找部门
                        var dept = await orgRep.GetFirstAsync(o => o.Code == deptItem);
                        if (dept != null)
                            deptId = dept.Id;
                    }

                    if (deptId.HasValue)
                    {
                        // 查询部门及其子部门的所有用户
                        var childOrgIds = await orgService.GetChildIdListWithSelfById(deptId.Value);
                        var users = await userRep.AsQueryable()
                            .Where(u => childOrgIds.Contains(u.OrgId) && u.IsDelete == false)
                            .Select(u => u.Id)
                            .ToListAsync();
                        approverIds.AddRange(users);
                    }
                }
            }
            else if (type is "orgparent" or "上级部门")
            {
                approverIds.AddRange(await GetParentOrgUsersAsync(scope, instance.StarterId));
            }
            else if (type is "orgchild" or "下级部门")
            {
                approverIds.AddRange(await GetChildOrgUsersAsync(scope, instance.StarterId));
            }
            else
            {
                _logger.LogWarning("[WorkflowEventSubscriptionService] 未知的审批人类型：{Type}", approverType);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WorkflowEventSubscriptionService] 获取审批人ID列表失败");
        }

        return approverIds.Distinct().ToList();
    }

    private static List<long> ParseIds(string scope)
    {
        return scope.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(id => long.TryParse(id.Trim(), out var result) ? result : (long?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();
    }

    private async Task<List<long>> GetParentOrgUsersAsync(IServiceScope scope, long starterId)
    {
        var userRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<SysUser>>();
        var orgRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<SysOrg>>();

        var starter = await userRep.GetByIdAsync(starterId);
        if (starter?.OrgId <= 0) return new List<long>();

        var starterOrg = await orgRep.GetByIdAsync(starter.OrgId);
        if (starterOrg?.Pid <= 0) return new List<long>();

        return await userRep.AsQueryable()
            .Where(u => u.OrgId == starterOrg.Pid && u.IsDelete == false)
            .Select(u => u.Id)
            .ToListAsync();
    }

    private async Task<List<long>> GetChildOrgUsersAsync(IServiceScope scope, long starterId)
    {
        var userRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<SysUser>>();
        var orgService = scope.ServiceProvider.GetRequiredService<SysOrgService>();

        var starter = await userRep.GetByIdAsync(starterId);
        if (starter?.OrgId <= 0) return new List<long>();

        var childOrgIds = await orgService.GetChildIdListWithSelfById(starter.OrgId);
        var result = new List<long>();

        foreach (var orgId in childOrgIds)
        {
            var users = await userRep.AsQueryable()
                .Where(u => u.OrgId == orgId && u.IsDelete == false)
                .Select(u => u.Id)
                .ToListAsync();
            result.AddRange(users);
        }

        return result;
    }

    #endregion 私有辅助方法
}