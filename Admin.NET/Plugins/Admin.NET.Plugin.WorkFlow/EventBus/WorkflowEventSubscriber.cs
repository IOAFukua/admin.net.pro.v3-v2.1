// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Furion.EventBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流事件订阅器
/// </summary>
public class WorkflowEventSubscriber : IEventSubscriber, ISingleton
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WorkflowEventSubscriber> _logger;

    public WorkflowEventSubscriber(IServiceScopeFactory scopeFactory, ILogger<WorkflowEventSubscriber> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// 工作流步骤启动事件 - 创建待办任务
    /// </summary>
    /// <param name="context"></param>
    /// <returns></returns>
    [EventSubscribe("WorkflowStepStarted")]
    public async Task OnWorkflowStepStarted(EventHandlerExecutingContext context)
    {
        _logger.LogDebug("WorkflowStepStarted 事件开始处理");

        // 从事件中获取数据
        var payload = context.GetPayload<Dictionary<string, object>>();
        if (payload == null)
        {
            _logger.LogWarning("WorkflowStepStarted 事件负载为空");
            return;
        }

        if (!payload.ContainsKey("InstanceCode") || !payload.ContainsKey("NodeCode"))
        {
            _logger.LogWarning("WorkflowStepStarted 事件负载缺少必要字段 - Keys: {Keys}", string.Join(",", payload.Keys));
            return;
        }

        var instanceCode = payload["InstanceCode"]?.ToString() ?? string.Empty;
        var nodeCode = payload["NodeCode"]?.ToString() ?? string.Empty;

        // 安全地获取 StepId，处理 JsonElement 类型
        long stepId = 0L;
        if (payload.ContainsKey("StepId") && payload["StepId"] != null)
        {
            var stepIdValue = payload["StepId"];
            if (stepIdValue is JsonElement jsonElement)
            {
                if (jsonElement.ValueKind == System.Text.Json.JsonValueKind.Number)
                {
                    stepId = jsonElement.GetInt64();
                }
                else if (jsonElement.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    long.TryParse(jsonElement.GetString(), out stepId);
                }
            }
            else if (stepIdValue is long l)
            {
                stepId = l;
            }
            else if (stepIdValue is int i)
            {
                stepId = i;
            }
            else
            {
                long.TryParse(stepIdValue?.ToString(), out stepId);
            }
        }

        using var scope = _scopeFactory.CreateScope();
        var services = scope.ServiceProvider;

        try
        {
            _logger.LogDebug("收到工作流步骤启动事件 - InstanceCode: {InstanceCode}, NodeCode: {NodeCode}, StepId: {StepId}", instanceCode, nodeCode, stepId);

            var instanceRep = services.GetRequiredService<SqlSugarRepository<WorkflowInstance>>();
            var stepInstanceRep = services.GetRequiredService<SqlSugarRepository<WorkflowStepInstance>>();
            var todoRep = services.GetRequiredService<SqlSugarRepository<WorkflowTodo>>();
            var logRep = services.GetRequiredService<SqlSugarRepository<WorkflowExecutionLog>>();
            var definitionRep = services.GetRequiredService<SqlSugarRepository<WorkflowDefinition>>();

            // 获取工作流实例
            var instance = await instanceRep.GetFirstAsync(i => i.InstanceCode == instanceCode);
            if (instance == null)
            {
                _logger.LogWarning("未找到工作流实例 - InstanceCode: {InstanceCode}", instanceCode);
                return;
            }

            // 获取工作流定义
            var definition = await definitionRep.GetFirstAsync(d => d.WorkflowCode == instance.WorkflowCode && d.IsLatest);
            if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
            {
                _logger.LogWarning("未找到工作流定义或定义 JSON 为空 - WorkflowCode: {WorkflowCode}", instance.WorkflowCode);
                return;
            }

            // 解析工作流定义
            var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
            if (dslDefinition == null)
            {
                _logger.LogWarning("解析工作流定义失败 - WorkflowCode: {WorkflowCode}", instance.WorkflowCode);
                return;
            }

            // 查找节点
            var node = dslDefinition.Nodes.FirstOrDefault(n =>
                (n.Code != null && n.Code == nodeCode) || n.Id == nodeCode);
            if (node == null)
            {
                _logger.LogWarning("未找到节点 - NodeCode: {NodeCode}", nodeCode);
                return;
            }
            if (node.Type != WorkflowDslNodeType.UserTask)
            {
                _logger.LogDebug("节点类型不是用户任务 - NodeType: {NodeType}", node.Type);
                return;
            }

            _logger.LogDebug("找到节点 - NodeCode: {NodeCode}, NodeName: {NodeName}, ApproverType: {ApproverType}, ApproverScope: {ApproverScope}",
                nodeCode, node.Name, node.Approval?.ApproverType, node.Approval?.ApproverScope);

            // 查找父节点（通过边的关系）
            string? parentStepCode = null;
            var incomingEdges = dslDefinition.Edges.Where(e => e.TargetNodeId == nodeCode || e.TargetNodeId == node.Id).ToList();
            if (incomingEdges.Any())
            {
                // 找到第一个指向当前节点的边
                var incomingEdge = incomingEdges.First();
                var parentNode = dslDefinition.Nodes.FirstOrDefault(n => n.Id == incomingEdge.SourceNodeId);

                // 如果父节点不是 Start 节点，则设置父节点编码
                if (parentNode != null && parentNode.Type != WorkflowDslNodeType.Start)
                {
                    parentStepCode = parentNode.Code ?? parentNode.Id;
                    _logger.LogDebug("找到父节点 - ParentStepCode: {ParentStepCode}, ParentNodeName: {ParentNodeName}", parentStepCode, parentNode.Name);
                }
                else
                {
                    _logger.LogDebug("当前节点的父节点是 Start 节点或未找到，不设置 ParentStepCode");
                }
            }
            else
            {
                _logger.LogDebug("当前节点没有入边，不设置 ParentStepCode");
            }

            // 查找或创建步骤实例
            var stepInstance = await stepInstanceRep.GetFirstAsync(s =>
                s.InstanceCode == instanceCode && s.StepCode == nodeCode);

            if (stepInstance == null)
            {
                stepInstance = new WorkflowStepInstance
                {
                    InstanceId = instance.Id,
                    InstanceCode = instanceCode,
                    StepId = stepId,
                    StepCode = nodeCode,
                    StepName = node.Name ?? nodeCode,
                    StepType = "UserTask",
                    Status = (int)WorkflowStepStatusEnum.Running,
                    StartTime = DateTime.Now,
                    ApprovalMode = node.Approval?.Mode,
                    ApproverType = node.Approval?.ApproverType,
                    ApproverScope = node.Approval?.ApproverScope,
                    ParentStepCode = parentStepCode
                };

                stepInstance.Id = await stepInstanceRep.AsInsertable(stepInstance).ExecuteReturnSnowflakeIdAsync();
                _logger.LogInformation("创建步骤实例 - StepCode: {StepCode}, ParentStepCode: {ParentStepCode}", nodeCode, parentStepCode);
            }
            else
            {
                stepInstance.Status = (int)WorkflowStepStatusEnum.Running;
                stepInstance.StartTime = DateTime.Now;
                if (string.IsNullOrWhiteSpace(stepInstance.ApproverType))
                {
                    stepInstance.ApprovalMode = node.Approval?.Mode;
                    stepInstance.ApproverType = node.Approval?.ApproverType;
                    stepInstance.ApproverScope = node.Approval?.ApproverScope;
                }
                // 如果步骤实例的 ParentStepCode 为空，则设置它
                if (string.IsNullOrWhiteSpace(stepInstance.ParentStepCode))
                {
                    stepInstance.ParentStepCode = parentStepCode;
                    _logger.LogDebug("更新步骤实例的 ParentStepCode - StepCode: {StepCode}, ParentStepCode: {ParentStepCode}", nodeCode, parentStepCode);
                }
                await stepInstanceRep.UpdateAsync(stepInstance);
            }

            // 创建待办任务
            await CreateTodoTasksAsync(services, instance, stepInstance, node.Approval, todoRep, logRep, instanceCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理工作流步骤启动事件失败 - InstanceCode: {InstanceCode}, NodeCode: {NodeCode}", instanceCode, nodeCode);
            // 记录详细异常信息到日志
            var logRep = services.GetRequiredService<SqlSugarRepository<WorkflowExecutionLog>>();
            try
            {
                var errorLog = new WorkflowExecutionLog
                {
                    InstanceCode = instanceCode,
                    StepCode = nodeCode,
                    ActionType = "error",
                    ActionContent = $"处理工作流步骤启动事件失败：{ex.Message}",
                    Result = "error",
                    ErrorMessage = ex.ToString()
                };
                await logRep.InsertAsync(errorLog);
            }
            catch
            {
                // 忽略日志记录失败
            }
        }
    }

    /// <summary>
    /// 创建待办任务
    /// </summary>
    private async Task CreateTodoTasksAsync(
        IServiceProvider services,
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowDslApprovalStrategy? approval,
        SqlSugarRepository<WorkflowTodo> todoRep,
        SqlSugarRepository<WorkflowExecutionLog> logRep,
        string instanceCode)
    {
        var approverType = stepInstance.ApproverType ?? approval?.ApproverType;
        var approverScope = stepInstance.ApproverScope ?? approval?.ApproverScope;

        if (string.IsNullOrWhiteSpace(approverType) || string.IsNullOrWhiteSpace(approverScope))
        {
            var log = new WorkflowExecutionLog
            {
                InstanceCode = instanceCode,
                StepCode = stepInstance.StepCode,
                ActionType = "warning",
                ActionContent = $"步骤 {stepInstance.StepName} 未配置审批人（类型：{approverType}，范围：{approverScope}）",
                Result = "warning"
            };
            await logRep.InsertAsync(log);
            _logger.LogWarning("步骤 {StepName} 未配置审批人 - 类型：{ApproverType}，范围：{ApproverScope}", stepInstance.StepName, approverType, approverScope);
            return;
        }

        _logger.LogDebug("开始获取审批人 - 类型：{ApproverType}，范围：{ApproverScope}", approverType, approverScope);

        // 获取审批人ID列表
        var approverIds = await GetApproverIdsAsync(services, approverType, approverScope, instance);
        _logger.LogDebug("获取到审批人数量：{ApproverCount}，审批人ID：{ApproverIds}", approverIds?.Count ?? 0, string.Join(",", approverIds ?? new List<long>()));

        if (approverIds == null || approverIds.Count == 0)
        {
            var log = new WorkflowExecutionLog
            {
                InstanceCode = instanceCode,
                StepCode = stepInstance.StepCode,
                ActionType = "warning",
                ActionContent = $"步骤 {stepInstance.StepName} 未找到审批人（类型：{approverType}，范围：{approverScope}）",
                Result = "warning"
            };
            await logRep.InsertAsync(log);
            _logger.LogWarning("步骤 {StepName} 未找到审批人 - 类型：{ApproverType}，范围：{ApproverScope}", stepInstance.StepName, approverType, approverScope);
            return;
        }

        // 保存审批人ID到步骤实例
        stepInstance.ApproverIds = string.Join(",", approverIds);
        var stepInstanceRep = services.GetRequiredService<SqlSugarRepository<WorkflowStepInstance>>();
        await stepInstanceRep.UpdateAsync(stepInstance);

        // 创建待办任务
        var userRep = services.GetRequiredService<SqlSugarRepository<SysUser>>();
        var createdCount = 0;
        var createdTodos = new List<WorkflowTodo>();
        foreach (var approverId in approverIds)
        {
            // 检查是否已存在待办任务
            var existingTodo = await todoRep.GetFirstAsync(t =>
                t.InstanceId == instance.Id &&
                t.StepInstanceId == stepInstance.Id &&
                t.TodoUserId == approverId &&
                t.Status == 0);

            if (existingTodo != null)
            {
                _logger.LogDebug("待办任务已存在，跳过 - ApproverId: {ApproverId}", approverId);
                continue; // 已存在，跳过
            }

            var user = await userRep.GetByIdAsync(approverId);
            var userName = user != null ? (!string.IsNullOrWhiteSpace(user.RealName) ? user.RealName : user.Account) : $"用户{approverId}";

            var todo = new WorkflowTodo
            {
                InstanceId = instance.Id,
                InstanceCode = instance.InstanceCode,
                WorkflowCode = instance.WorkflowCode,
                FlowCode = instance.FlowCode,
                StepInstanceId = stepInstance.Id,
                StepCode = stepInstance.StepCode,
                Title = $"审批：{stepInstance.StepName}",
                TodoType = "todo",
                TodoUserId = approverId,
                TodoUserName = userName,
                StarterId = instance.StarterId,
                StarterName = instance.StarterName,
                Priority = 2,
                Status = 0,
                Deadline = stepInstance.ExpectedCompleteTime
            };

            await todoRep.InsertAsync(todo);
            createdCount++;
            createdTodos.Add(todo);
            _logger.LogInformation("已创建待办任务 - TodoId: {TodoId}, ApproverId: {ApproverId}, ApproverName: {ApproverName}", todo.Id, approverId, userName);
        }

        if (createdTodos.Count > 0)
        {
            var notificationService = services.GetRequiredService<WorkflowNotificationService>();
            await notificationService.SendTodoCreatedNotificationsAsync(instance, stepInstance, createdTodos);
        }

        _logger.LogInformation("待办任务创建完成 - 共创建 {CreatedCount} 个待办任务", createdCount);
    }

    /// <summary>
    /// 获取审批人ID列表
    /// </summary>
    private async Task<List<long>> GetApproverIdsAsync(IServiceProvider services, string approverType, string approverScope, WorkflowInstance instance)
    {
        var approverIds = new List<long>();

        try
        {
            switch (approverType.ToLower())
            {
                case "user":
                case "指定成员":
                    // 解析格式：user:1001,user:1002 或 1001,1002
                    var userIds = approverScope.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(item =>
                        {
                            var trimmed = item.Trim();
                            // 支持 user:1001 格式
                            if (trimmed.StartsWith("user:", StringComparison.OrdinalIgnoreCase))
                            {
                                trimmed = trimmed.Substring(5); // 移除 "user:" 前缀
                            }
                            return long.TryParse(trimmed, out var uid) ? uid : (long?)null;
                        })
                        .Where(id => id.HasValue)
                        .Select(id => id!.Value)
                        .ToList();
                    approverIds.AddRange(userIds);
                    break;

                case "role":
                case "指定角色":
                    // 解析格式：role:manager,role:admin 或 1001,1002
                    var roleItems = approverScope.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(item =>
                        {
                            var trimmed = item.Trim();
                            // 支持 role:manager 格式（通过角色编码查找）或 role:1001 格式（通过角色ID查找）
                            if (trimmed.StartsWith("role:", StringComparison.OrdinalIgnoreCase))
                            {
                                trimmed = trimmed.Substring(5); // 移除 "role:" 前缀
                            }
                            return trimmed;
                        })
                        .ToList();

                    var userRoleService = services.GetRequiredService<SysUserRoleService>();
                    var roleRep = services.GetRequiredService<SqlSugarRepository<SysRole>>();

                    foreach (var roleItem in roleItems)
                    {
                        long? roleId = null;
                        // 尝试按ID解析
                        if (long.TryParse(roleItem, out var rid))
                        {
                            roleId = rid;
                        }
                        else
                        {
                            // 尝试按编码查找
                            var role = await roleRep.GetFirstAsync(r => r.Code == roleItem);
                            if (role != null)
                                roleId = role.Id;
                        }

                        if (roleId.HasValue)
                        {
                            var userIdList = await userRoleService.GetUserIdList(roleId.Value);
                            approverIds.AddRange(userIdList);
                        }
                    }
                    break;

                case "dept":
                case "指定部门":
                case "org":
                    // 解析格式：dept:100,dept:200 或 100,200
                    var deptIds = approverScope.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(item =>
                        {
                            var trimmed = item.Trim();
                            // 支持 dept:100 格式
                            if (trimmed.StartsWith("dept:", StringComparison.OrdinalIgnoreCase))
                            {
                                trimmed = trimmed.Substring(5); // 移除 "dept:" 前缀
                            }
                            return long.TryParse(trimmed, out var did) ? did : (long?)null;
                        })
                        .Where(id => id.HasValue)
                        .Select(id => id!.Value)
                        .ToList();

                    var userRep = services.GetRequiredService<SqlSugarRepository<SysUser>>();
                    foreach (var deptId in deptIds)
                    {
                        var userIdList = await userRep.AsQueryable()
                            .Where(u => u.OrgId == deptId && !u.IsDelete)
                            .Select(u => u.Id)
                            .ToListAsync();
                        approverIds.AddRange(userIdList);
                    }
                    break;

                case "orgparent":
                case "上级部门":
                    var userRep2 = services.GetRequiredService<SqlSugarRepository<SysUser>>();
                    var orgRep = services.GetRequiredService<SqlSugarRepository<SysOrg>>();
                    var starter = await userRep2.GetByIdAsync(instance.StarterId);
                    if (starter != null && starter.OrgId > 0)
                    {
                        var starterOrg = await orgRep.GetByIdAsync(starter.OrgId);
                        if (starterOrg != null && starterOrg.Pid > 0)
                        {
                            var parentOrgUsers = await userRep2.AsQueryable()
                                .Where(u => u.OrgId == starterOrg.Pid && !u.IsDelete)
                                .Select(u => u.Id)
                                .ToListAsync();
                            approverIds.AddRange(parentOrgUsers);
                        }
                    }
                    break;

                case "orgchild":
                case "下级部门":
                    var userRep3 = services.GetRequiredService<SqlSugarRepository<SysUser>>();
                    var orgService = services.GetRequiredService<SysOrgService>();
                    var starter2 = await userRep3.GetByIdAsync(instance.StarterId);
                    if (starter2 != null && starter2.OrgId > 0)
                    {
                        var childOrgIds = await orgService.GetChildIdListWithSelfById(starter2.OrgId);
                        foreach (var childOrgId in childOrgIds)
                        {
                            var childOrgUsers = await userRep3.AsQueryable()
                                .Where(u => u.OrgId == childOrgId && !u.IsDelete)
                                .Select(u => u.Id)
                                .ToListAsync();
                            approverIds.AddRange(childOrgUsers);
                        }
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取审批人ID列表失败");
        }

        return approverIds.Distinct().ToList();
    }
}