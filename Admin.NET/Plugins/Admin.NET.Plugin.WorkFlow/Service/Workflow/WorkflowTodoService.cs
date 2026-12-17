// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流待办服务接口
/// </summary>
public interface IWorkflowTodoService
{
    /// <summary>
    /// 为指定节点创建步骤实例和待办任务
    /// </summary>
    /// <param name="instanceCode">工作流实例编码</param>
    /// <param name="nodeCode">节点编码</param>
    /// <param name="stepId">步骤ID（可选）</param>
    Task CreateStepTodosAsync(string instanceCode, string nodeCode, long stepId = 0);

    /// <summary>
    /// 为指定步骤创建抄送待办任务（TodoType = cc）
    /// </summary>
    /// <param name="instance">工作流实例</param>
    /// <param name="stepInstance">步骤实例</param>
    /// <param name="ccType">抄送人类型（user/role/dept/orgparent 等）</param>
    /// <param name="ccScope">抄送范围</param>
    Task CreateCcTodosAsync(WorkflowInstance instance, WorkflowStepInstance stepInstance, string? ccType, string? ccScope);
}

/// <summary>
/// 工作流待办服务实现
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 50, Description = "工作流待办管理")]
[Route("api/workflow")]
public class WorkflowTodoService : IWorkflowTodoService, IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<WorkflowInstance> _instanceRep;
    private readonly SqlSugarRepository<WorkflowStepInstance> _stepInstanceRep;
    private readonly SqlSugarRepository<WorkflowTodo> _todoRep;
    private readonly SqlSugarRepository<WorkflowExecutionLog> _logRep;
    private readonly SqlSugarRepository<WorkflowDefinition> _definitionRep;
    private readonly SqlSugarRepository<SysUser> _userRep;
    private readonly SqlSugarRepository<SysRole> _roleRep;
    private readonly SqlSugarRepository<SysOrg> _orgRep;
    private readonly SqlSugarRepository<WorkflowFlow> _flowRep;
    private readonly SysUserRoleService _userRoleService;
    private readonly SysOrgService _orgService;
    private readonly WorkflowNotificationService _notificationService;
    private readonly ILogger<WorkflowTodoService> _logger;

    public WorkflowTodoService(
        SqlSugarRepository<WorkflowInstance> instanceRep,
        SqlSugarRepository<WorkflowStepInstance> stepInstanceRep,
        SqlSugarRepository<WorkflowTodo> todoRep,
        SqlSugarRepository<WorkflowExecutionLog> logRep,
        SqlSugarRepository<WorkflowDefinition> definitionRep,
        SqlSugarRepository<SysUser> userRep,
        SqlSugarRepository<SysRole> roleRep,
        SqlSugarRepository<SysOrg> orgRep,
        SqlSugarRepository<WorkflowFlow> flowRep,
        SysUserRoleService userRoleService,
        SysOrgService orgService,
        WorkflowNotificationService notificationService,
        ILogger<WorkflowTodoService> logger)
    {
        _instanceRep = instanceRep;
        _stepInstanceRep = stepInstanceRep;
        _todoRep = todoRep;
        _logRep = logRep;
        _definitionRep = definitionRep;
        _userRep = userRep;
        _roleRep = roleRep;
        _orgRep = orgRep;
        _flowRep = flowRep;
        _userRoleService = userRoleService;
        _orgService = orgService;
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <summary>
    /// 获取当前用户的待办列表
    /// </summary>
    [HttpPost("todos")]
    public async Task<SqlSugarPagedList<WorkflowTodoOutput>> GetTodos([FromBody] WorkflowTodoPageInput input)
    {
        var (userId, _, _, _) = WorkflowUserHelper.GetCurrentUser();

        var query = _todoRep.AsQueryable()
            .InnerJoin<WorkflowFlow>((t, f) => t.FlowCode == f.Code)
            .InnerJoin<WorkflowStepInstance>((t, f, s) => t.StepInstanceId == s.Id)
            .InnerJoin<WorkflowInstance>((t, f, s, i) => t.InstanceId == i.Id)
            .Where(t => t.TodoUserId == userId && t.IsDelete == false)
            .Where((t, f, s, i) => f.IsDelete == false && s.IsDelete == false && i.IsDelete == false)
            // 如果 IsCompleted 为 true，只返回已办任务（Status != 0，即已处理和已拒绝）
            .WhereIF(input.IsCompleted == true, t => t.Status != 0)
            // 如果 IsCompleted 为 false 或 null，且 Status 有值，则按 Status 过滤（待办里面不显示已抄送的）
            // 如果 IsCompleted 为 false 或 null，且 Status 为 null，则返回所有状态（包括待处理）
            .WhereIF(input.IsCompleted != true && input.Status.HasValue, t => t.Status == input.Status && t.TodoType != "cc")
            .WhereIF(!string.IsNullOrWhiteSpace(input.TodoType), t => t.TodoType == input.TodoType)
            .WhereIF(!string.IsNullOrWhiteSpace(input.WorkflowCode), t => t.WorkflowCode == input.WorkflowCode)
            .WhereIF(input.Priority.HasValue, t => t.Priority == input.Priority)
            .WhereIF(input.FlowId.HasValue, (t, f, s, i) => f.Id == input.FlowId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.BusinessType), t => t.BusinessType == input.BusinessType)
            .WhereIF(!string.IsNullOrWhiteSpace(input.BusinessModule), t => t.BusinessModule == input.BusinessModule)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), t => t.Title != null && t.Title.Contains(input.Keyword!));

        // 已办任务按处理时间排序，待办任务按创建时间排序
        if (input.IsCompleted == true)
        {
            query = query.OrderByDescending(t => t.HandleTime ?? t.UpdateTime);
        }
        else
        {
            query = query.OrderByDescending(t => t.CreateTime);
        }

        var selectQuery = query
            .Select((t, f, s, i) => new WorkflowTodoOutput
            {
                Id = t.Id,
                InstanceId = t.InstanceId,
                InstanceCode = t.InstanceCode,
                WorkflowCode = t.WorkflowCode,
                FlowCode = t.FlowCode,
                FlowId = f.Id,
                FlowName = f.Name,
                FlowCategory = f.Category,
                StepInstanceId = t.StepInstanceId,
                StepCode = t.StepCode,
                StepName = s.StepName,
                ApprovalMode = s.ApprovalMode,
                Title = t.Title,
                TodoType = t.TodoType,
                TodoUserId = t.TodoUserId,
                TodoUserName = t.TodoUserName,
                StarterId = t.StarterId,
                StarterName = t.StarterName,
                StarterDeptName = i.StarterDeptName,
                Priority = t.Priority,
                Status = t.Status,
                Deadline = t.Deadline,
                CreateTime = t.CreateTime,
                InstanceStartTime = i.StartTime,
                HandleTime = t.HandleTime,
                HandleComment = t.HandleComment,
            });

        return await selectQuery.ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 删除当前用户的抄送/通知待办
    /// </summary>
    [HttpDelete("todos")]
    public async Task DeleteTodo([FromBody] BaseIdInput input)
    {
        var (userId, _, _, _) = WorkflowUserHelper.GetCurrentUser();

        var todo = await _todoRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("待办不存在");
        if (todo.TodoUserId != userId)
            throw Oops.Bah("无权删除该待办");

        if (todo.TodoType == "todo")
            throw Oops.Bah("待办任务不支持删除");

        await _todoRep.DeleteByIdAsync(todo.Id);
    }

    /// <summary>
    /// 获取当前用户的已办列表
    /// </summary>
    [HttpPost("todos/history")]
    public async Task<SqlSugarPagedList<WorkflowTodoOutput>> GetTodosHistory([FromBody] WorkflowTodoPageInput input)
    {
        var (userId, _, _, _) = WorkflowUserHelper.GetCurrentUser();

        var query = _todoRep.AsQueryable()
            .InnerJoin<WorkflowFlow>((t, f) => t.FlowCode == f.Code)
            .InnerJoin<WorkflowStepInstance>((t, f, s) => t.StepInstanceId == s.Id)
            .InnerJoin<WorkflowInstance>((t, f, s, i) => t.InstanceId == i.Id)
            .Where(t => t.TodoUserId == userId && t.Status != 0 && t.IsDelete == false)
            .Where((t, f, s, i) => f.IsDelete == false && s.IsDelete == false && i.IsDelete == false)
            .WhereIF(!string.IsNullOrWhiteSpace(input.TodoType), t => t.TodoType == input.TodoType)
            .WhereIF(!string.IsNullOrWhiteSpace(input.WorkflowCode), t => t.WorkflowCode == input.WorkflowCode)
            .WhereIF(input.Priority.HasValue, t => t.Priority == input.Priority)
            .WhereIF(input.FlowId.HasValue, (t, f, s, i) => f.Id == input.FlowId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.BusinessType), t => t.BusinessType == input.BusinessType)
            .WhereIF(!string.IsNullOrWhiteSpace(input.BusinessModule), t => t.BusinessModule == input.BusinessModule)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), t => t.Title != null && t.Title.Contains(input.Keyword!))
            .OrderByDescending(t => t.HandleTime ?? t.UpdateTime)
            .Select((t, f, s, i) => new WorkflowTodoOutput
            {
                Id = t.Id,
                InstanceId = t.InstanceId,
                InstanceCode = t.InstanceCode,
                WorkflowCode = t.WorkflowCode,
                FlowCode = t.FlowCode,
                FlowId = f.Id,
                FlowName = f.Name,
                FlowCategory = f.Category,
                StepInstanceId = t.StepInstanceId,
                StepCode = t.StepCode,
                StepName = s.StepName,
                ApprovalMode = s.ApprovalMode,
                Title = t.Title,
                TodoType = t.TodoType,
                TodoUserId = t.TodoUserId,
                TodoUserName = t.TodoUserName,
                StarterId = t.StarterId,
                StarterName = t.StarterName,
                StarterDeptName = i.StarterDeptName,
                Priority = t.Priority,
                Status = t.Status,
                Deadline = t.Deadline,
                HandleTime = t.HandleTime,
                HandleComment = t.HandleComment,
                CreateTime = t.CreateTime,
                InstanceStartTime = i.StartTime
            });

        return await query.ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 获取当前用户的抄送列表（TodoType = cc）
    /// </summary>
    [HttpPost("todos/cc")]
    public async Task<SqlSugarPagedList<WorkflowTodoOutput>> GetCcTodos([FromBody] WorkflowTodoPageInput input)
    {
        // 强制限定为抄送类型
        input.TodoType = "cc";
        return await GetTodos(input);
    }

    /// <summary>
    /// 为指定节点创建步骤实例和待办任务
    /// </summary>
    [NonAction]
    public async Task CreateStepTodosAsync(string instanceCode, string nodeCode, long stepId = 0)
    {
        _logger?.LogDebug("CreateStepTodosAsync - InstanceCode: {InstanceCode}, NodeCode: {NodeCode}", instanceCode, nodeCode);

        // 获取工作流实例
        var instance = await _instanceRep.GetFirstAsync(i => i.InstanceCode == instanceCode);
        if (instance == null)
        {
            _logger?.LogWarning("未找到工作流实例 - InstanceCode: {InstanceCode}", instanceCode);
            return;
        }

        // 获取工作流定义
        var definition = await _definitionRep.GetFirstAsync(d => d.WorkflowCode == instance.WorkflowCode && d.IsLatest == true);
        if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
        {
            _logger?.LogWarning("未找到工作流定义或定义JSON为空 - WorkflowCode: {WorkflowCode}", instance.WorkflowCode);
            return;
        }

        // 解析工作流定义
        var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
        if (dslDefinition == null)
        {
            _logger?.LogWarning("解析工作流定义失败 - InstanceCode: {InstanceCode}", instanceCode);
            return;
        }

        // 查找节点
        var node = dslDefinition.Nodes?.FirstOrDefault(n =>
            (n.Code != null && n.Code == nodeCode) || n.Id == nodeCode);
        if (node == null)
        {
            _logger?.LogWarning("未找到节点 - NodeCode: {NodeCode}", nodeCode);
            return;
        }
        if (node.Type != WorkflowDslNodeType.UserTask)
        {
            _logger?.LogDebug("节点类型不是用户任务 - NodeType: {NodeType}", node.Type);
            return;
        }

        _logger?.LogDebug("找到节点 - NodeCode: {NodeCode}, NodeName: {NodeName}, ApproverType: {ApproverType}",
            nodeCode, node.Name, node.Approval?.ApproverType);

        // 查找父节点
        string? parentStepCode = await FindParentStepCodeAsync(instanceCode, nodeCode, node.Id, dslDefinition);

        // 查找或创建步骤实例
        var stepInstance = await _stepInstanceRep.GetFirstAsync(s =>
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

            stepInstance.Id = await _stepInstanceRep.AsInsertable(stepInstance).ExecuteReturnSnowflakeIdAsync();
            _logger?.LogDebug("创建步骤实例 - StepCode: {StepCode}, ParentStepCode: {ParentStepCode}", nodeCode, parentStepCode);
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
            if (string.IsNullOrWhiteSpace(stepInstance.ParentStepCode))
            {
                stepInstance.ParentStepCode = parentStepCode;
            }
            await _stepInstanceRep.UpdateAsync(stepInstance);
        }

        // 创建待办任务
        await CreateTodoTasksAsync(instance, stepInstance, node.Approval);
    }

    /// <summary>
    /// 为指定步骤创建抄送待办任务（TodoType = cc）
    /// </summary>
    public async Task CreateCcTodosAsync(WorkflowInstance instance, WorkflowStepInstance stepInstance, string? ccType, string? ccScope)
    {
        var typeLower = ccType?.Trim().ToLower();
        if (string.IsNullOrWhiteSpace(typeLower))
        {
            return;
        }

        // 对于需要审批范围的类型，如果 scope 为空则视为未配置；
        // 对于 orgparent/orgchild 这类不依赖 scope 的类型，允许 scope 为空继续执行。
        if (string.IsNullOrWhiteSpace(ccScope) &&
            typeLower is not ("orgparent" or "上级部门" or "orgchild" or "下级部门"))
        {
            var log = new WorkflowExecutionLog
            {
                InstanceCode = instance.InstanceCode,
                StepCode = stepInstance.StepCode,
                ActionType = "warning",
                ActionContent = $"步骤 {stepInstance.StepName} 未配置抄送范围（类型：{ccType}，范围：{ccScope}）",
                Result = "warning"
            };
            await _logRep.InsertAsync(log);
            _logger?.LogWarning("步骤 {StepName} 未配置抄送范围 - 类型：{CcType}，范围：{CcScope}",
                stepInstance.StepName, ccType, ccScope);
            return;
        }

        // 复用审批人选择逻辑获取抄送人ID
        _logger?.LogInformation("开始获取抄送人 - 步骤名称: {StepName}, 抄送人类型: {CcType}, 抄送范围: {CcScope}",
            stepInstance.StepName, ccType, ccScope);
        var ccUserIds = await GetApproverIdsAsync(ccType!, ccScope ?? string.Empty, instance);
        _logger?.LogInformation("获取到抄送人数量：{Count}，抄送人ID：{Ids}", ccUserIds?.Count ?? 0, string.Join(",", ccUserIds ?? new List<long>()));

        if (ccUserIds == null || ccUserIds.Count == 0)
        {
            var log = new WorkflowExecutionLog
            {
                InstanceCode = instance.InstanceCode,
                StepCode = stepInstance.StepCode,
                ActionType = "warning",
                ActionContent = $"步骤 {stepInstance.StepName} 未找到抄送人（类型：{ccType}，范围：{ccScope}）",
                Result = "warning"
            };
            await _logRep.InsertAsync(log);
            _logger?.LogWarning("步骤 {StepName} 未找到抄送人 - 类型：{CcType}，范围：{CcScope}",
                stepInstance.StepName, ccType, ccScope);
            return;
        }

        var createdCount = 0;
        var skippedCount = 0;
        foreach (var userId in ccUserIds.Distinct())
        {
            // 已存在同实例、同步骤、同用户的未删除抄送记录则跳过
            var existing = await _todoRep.GetFirstAsync(t =>
                t.InstanceId == instance.Id &&
                t.StepInstanceId == stepInstance.Id &&
                t.TodoUserId == userId &&
                t.TodoType == "cc" &&
                t.IsDelete == false);
            if (existing != null)
            {
                skippedCount++;
                continue;
            }

            var user = await _userRep.GetByIdAsync(userId);
            var userName = user != null ? (!string.IsNullOrWhiteSpace(user.RealName) ? user.RealName : user.Account) : $"用户{userId}";

            var todo = new WorkflowTodo
            {
                InstanceId = instance.Id,
                InstanceCode = instance.InstanceCode,
                WorkflowCode = instance.WorkflowCode,
                FlowCode = instance.FlowCode,
                StepInstanceId = stepInstance.Id,
                StepCode = stepInstance.StepCode,
                Title = $"抄送：{stepInstance.StepName}",
                TodoType = "cc",
                TodoUserId = userId,
                TodoUserName = userName,
                StarterId = instance.StarterId,
                StarterName = instance.StarterName,
                BusinessModule = instance.BusinessModule,
                BusinessId = instance.BusinessId,
                Priority = 2,
                Status = 0,
                Deadline = null
            };

            await _todoRep.InsertAsync(todo);
            createdCount++;
        }

        _logger?.LogInformation("抄送待办创建完成 - StepInstanceId: {StepInstanceId}, 共创建 {CreatedCount} 个抄送任务，跳过 {SkippedCount} 个（已存在）",
            stepInstance.Id, createdCount, skippedCount);
    }

    /// <summary>
    /// 查找父节点编码
    /// </summary>
    private async Task<string?> FindParentStepCodeAsync(string instanceCode, string nodeCode, string nodeId, WorkflowCoreDslDefinition dslDefinition)
    {
        var incomingEdges = dslDefinition.Edges?.Where(e => e.TargetNodeId == nodeCode || e.TargetNodeId == nodeId).ToList();
        if (incomingEdges == null || !incomingEdges.Any())
        {
            return null;
        }

        var incomingEdge = incomingEdges.First();
        var parentNode = dslDefinition.Nodes?.FirstOrDefault(n => n.Id == incomingEdge.SourceNodeId);

        if (parentNode == null || parentNode.Type == WorkflowDslNodeType.Start || parentNode.Type == WorkflowDslNodeType.Gateway)
        {
            return null;
        }

        // 查找已存在的父节点步骤实例
        var parentStepInstance = await _stepInstanceRep.GetFirstAsync(s =>
            s.InstanceCode == instanceCode && (s.StepCode == parentNode.Code || s.StepCode == parentNode.Id));

        return parentStepInstance?.StepCode ?? parentNode.Code ?? parentNode.Id;
    }

    /// <summary>
    /// 创建待办任务
    /// </summary>
    private async Task CreateTodoTasksAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        WorkflowDslApprovalStrategy? approval)
    {
        var approverType = stepInstance.ApproverType ?? approval?.ApproverType;
        var approverScope = stepInstance.ApproverScope ?? approval?.ApproverScope;

        var typeLower = approverType?.ToLower();
        if (string.IsNullOrWhiteSpace(typeLower))
        {
            var log = new WorkflowExecutionLog
            {
                InstanceCode = instance.InstanceCode,
                StepCode = stepInstance.StepCode,
                ActionType = "warning",
                ActionContent = $"步骤 {stepInstance.StepName} 未配置审批人（类型：{approverType}，范围：{approverScope}）",
                Result = "warning"
            };
            await _logRep.InsertAsync(log);
            _logger?.LogWarning("步骤 {StepName} 未配置审批人 - 类型：{ApproverType}，范围：{ApproverScope}",
                stepInstance.StepName, approverType, approverScope);
            return;
        }

        // 对于需要审批范围的类型，如果 approverScope 为空则视为未配置；
        // 对于 orgparent/orgchild（提交人上级/下级部门）这类不依赖 scope 的类型，允许 scope 为空继续执行。
        if (string.IsNullOrWhiteSpace(approverScope) &&
            typeLower is not ("orgparent" or "上级部门" or "orgchild" or "下级部门"))
        {
            var log = new WorkflowExecutionLog
            {
                InstanceCode = instance.InstanceCode,
                StepCode = stepInstance.StepCode,
                ActionType = "warning",
                ActionContent = $"步骤 {stepInstance.StepName} 未配置审批人范围（类型：{approverType}，范围：{approverScope}）",
                Result = "warning"
            };
            await _logRep.InsertAsync(log);
            _logger?.LogWarning("步骤 {StepName} 未配置审批人范围 - 类型：{ApproverType}，范围：{ApproverScope}",
                stepInstance.StepName, approverType, approverScope);
            return;
        }

        // 获取审批人ID列表
        _logger?.LogInformation("开始获取审批人 - 步骤名称: {StepName}, 审批人类型: {ApproverType}, 审批范围: {ApproverScope}",
            stepInstance.StepName, approverType, approverScope);
        var approverIds = await GetApproverIdsAsync(approverType, approverScope, instance);
        _logger?.LogInformation("获取到审批人数量：{Count}，审批人ID：{Ids}", approverIds?.Count ?? 0, string.Join(",", approverIds ?? new List<long>()));

        if (approverIds == null || approverIds.Count == 0)
        {
            // 如果是部门类型，输出更详细的错误信息
            string errorDetail = "";
            if (approverType is "dept" or "指定部门" or "org")
            {
                try
                {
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

                    var detailList = new List<string>();
                    foreach (var deptItem in deptItems)
                    {
                        if (long.TryParse(deptItem, out var did))
                        {
                            var dept = await _orgRep.GetFirstAsync(o => o.Id == did);
                            if (dept != null)
                            {
                                var childOrgIds = await _orgService.GetChildIdListWithSelfById(did);
                                var userCount = await _userRep.CountAsync(u => childOrgIds.Contains(u.OrgId) && u.IsDelete == false);
                                detailList.Add($"部门ID:{did},名称:{dept.Name},子部门数:{childOrgIds.Count - 1},用户数:{userCount}");
                            }
                            else
                            {
                                detailList.Add($"部门ID:{did}不存在");
                            }
                        }
                        else
                        {
                            var dept = await _orgRep.GetFirstAsync(o => o.Code == deptItem);
                            if (dept != null)
                            {
                                var childOrgIds = await _orgService.GetChildIdListWithSelfById(dept.Id);
                                var userCount = await _userRep.CountAsync(u => childOrgIds.Contains(u.OrgId) && u.IsDelete == false);
                                detailList.Add($"部门Code:{deptItem},ID:{dept.Id},名称:{dept.Name},子部门数:{childOrgIds.Count - 1},用户数:{userCount}");
                            }
                            else
                            {
                                detailList.Add($"部门Code:{deptItem}不存在");
                            }
                        }
                    }
                    if (detailList.Count > 0)
                    {
                        errorDetail = "详情：" + string.Join("; ", detailList);
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "获取部门详情失败");
                    errorDetail = $"获取部门详情失败：{ex.Message}";
                }
            }

            var logContent = $"步骤 {stepInstance.StepName} 未找到审批人（类型：{approverType}，范围：{approverScope}）";
            if (!string.IsNullOrWhiteSpace(errorDetail))
            {
                logContent += "，" + errorDetail;
            }

            var log = new WorkflowExecutionLog
            {
                InstanceCode = instance.InstanceCode,
                StepCode = stepInstance.StepCode,
                ActionType = "warning",
                ActionContent = logContent,
                Result = "warning"
            };
            await _logRep.InsertAsync(log);
            _logger?.LogWarning("步骤 {StepName} 未找到审批人 - 类型：{ApproverType}，范围：{ApproverScope}，{ErrorDetail}",
                stepInstance.StepName, approverType, approverScope, errorDetail);
            return;
        }

        // 保存审批人ID到步骤实例
        stepInstance.ApproverIds = string.Join(",", approverIds);
        await _stepInstanceRep.UpdateAsync(stepInstance);

        // 创建待办任务
        var createdCount = 0;
        var skippedCount = 0;
        var createdTodos = new List<WorkflowTodo>();
        foreach (var approverId in approverIds)
        {
            // 检查是否已存在待办任务（只检查Status==0的待处理待办）
            var existingTodo = await _todoRep.GetFirstAsync(t =>
                t.InstanceId == instance.Id &&
                t.StepInstanceId == stepInstance.Id &&
                t.TodoUserId == approverId &&
                t.Status == 0);

            if (existingTodo != null)
            {
                skippedCount++;
                _logger?.LogInformation("跳过创建待办任务（已存在待处理待办）- StepInstanceId: {StepInstanceId}, ApproverId: {ApproverId}, ExistingTodoId: {TodoId}, Status: {Status}",
                    stepInstance.Id, approverId, existingTodo.Id, existingTodo.Status);
                continue;
            }

            // 检查是否存在历史待办（用于日志记录）
            var historicalTodos = await _todoRep.GetListAsync(t =>
                t.InstanceId == instance.Id &&
                t.StepInstanceId == stepInstance.Id &&
                t.TodoUserId == approverId &&
                t.Status != 0 &&
                t.IsDelete == false);

            if (historicalTodos.Any())
            {
                var statusList = string.Join(",", historicalTodos.Select(t => $"{t.Id}:Status={t.Status}"));
                _logger?.LogInformation("审批人存在历史待办记录（非待处理状态），将创建新待办 - StepInstanceId: {StepInstanceId}, ApproverId: {ApproverId}, HistoryTodos: {History}",
                    stepInstance.Id, approverId, statusList);
            }

            var user = await _userRep.GetByIdAsync(approverId);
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
                BusinessModule = instance.BusinessModule,
                BusinessId = instance.BusinessId,
                Priority = 2,
                Status = 0,
                Deadline = stepInstance.ExpectedCompleteTime
            };

            await _todoRep.InsertAsync(todo);
            createdCount++;
            createdTodos.Add(todo);
            _logger?.LogInformation("已创建待办任务 - StepInstanceId: {StepInstanceId}, TodoId: {TodoId}, ApproverId: {ApproverId}, ApproverName: {ApproverName}",
                stepInstance.Id, todo.Id, approverId, userName);
        }

        if (createdTodos.Count > 0)
        {
            await _notificationService.SendTodoCreatedNotificationsAsync(instance, stepInstance, createdTodos);
        }

        _logger?.LogInformation("待办任务创建完成 - StepInstanceId: {StepInstanceId}, 共创建 {CreatedCount} 个待办任务，跳过 {SkippedCount} 个（已存在待处理待办）",
            stepInstance.Id, createdCount, skippedCount);
    }

    /// <summary>
    /// 获取审批人ID列表
    /// </summary>
    private async Task<List<long>> GetApproverIdsAsync(string approverType, string approverScope, WorkflowInstance instance)
    {
        var approverIds = new List<long>();

        try
        {
            switch (approverType.ToLower())
            {
                case "user":
                case "指定成员":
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
                    approverIds.AddRange(userIds);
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
                        var roleId = await ResolveRoleIdAsync(roleItem);

                        if (roleId.HasValue)
                        {
                            var userIdList = await _userRoleService.GetUserIdList(roleId.Value);
                            approverIds.AddRange(userIdList);
                        }
                    }
                    break;

                case "dept":
                case "指定部门":
                case "org":
                    // 解析部门范围，支持 dept:code 或 dept:id 格式
                    _logger?.LogInformation("解析部门审批范围 - ApproverScope: {ApproverScope}", approverScope);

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

                    _logger?.LogInformation("解析部门审批范围 - 部门项数: {Count}, 部门列表: {DeptItems}",
                        deptItems.Count, string.Join(", ", deptItems));

                    foreach (var deptItem in deptItems)
                    {
                        long? deptId = null;
                        string? deptName = null;

                        // 先尝试解析为数字ID，如果解析成功，先验证ID是否存在
                        if (long.TryParse(deptItem, out var did))
                        {
                            // 先尝试通过ID查找
                            var deptById = await _orgRep.GetFirstAsync(o => o.Id == did);
                            if (deptById != null)
                            {
                                deptId = did;
                                deptName = deptById.Name;
                                _logger?.LogInformation("部门ID解析成功（通过ID查找）- DeptId: {DeptId}, DeptName: {DeptName}", deptId, deptName);
                            }
                            else
                            {
                                // ID不存在，尝试作为Code查找（可能前端保存的是纯数字的Code）
                                var deptByCode = await _orgRep.GetFirstAsync(o => o.Code == deptItem);
                                if (deptByCode != null)
                                {
                                    deptId = deptByCode.Id;
                                    deptName = deptByCode.Name;
                                    _logger?.LogInformation("部门解析成功（ID不存在，通过Code查找）- DeptCode: {DeptCode}, DeptId: {DeptId}, DeptName: {DeptName}",
                                        deptItem, deptId, deptName);
                                }
                                else
                                {
                                    _logger?.LogWarning("部门不存在（既不是ID也不是Code）- DeptValue: {DeptValue}", deptItem);
                                }
                            }
                        }
                        else
                        {
                            // 不是数字，直接通过Code查找部门
                            var dept = await _orgRep.GetFirstAsync(o => o.Code == deptItem);
                            if (dept != null)
                            {
                                deptId = dept.Id;
                                deptName = dept.Name;
                                _logger?.LogInformation("部门ID解析成功（Code查找）- DeptCode: {DeptCode}, DeptId: {DeptId}, DeptName: {DeptName}",
                                    deptItem, deptId, deptName);
                            }
                            else
                            {
                                _logger?.LogWarning("未找到部门 - DeptCode: {DeptCode}", deptItem);
                            }
                        }

                        if (deptId.HasValue)
                        {
                            // 查询部门及其子部门的所有用户
                            var childOrgIds = await _orgService.GetChildIdListWithSelfById(deptId.Value);
                            _logger?.LogInformation("部门及子部门ID列表 - DeptId: {DeptId}, DeptName: {DeptName}, 包含子部门数: {ChildCount}, 部门ID列表: {OrgIds}",
                                deptId.Value, deptName ?? "(未知)", childOrgIds.Count, string.Join(", ", childOrgIds));

                            var userIdList = await _userRep.AsQueryable()
                                .Where(u => childOrgIds.Contains(u.OrgId) && u.IsDelete == false)
                                .Select(u => u.Id)
                                .ToListAsync();

                            _logger?.LogInformation("部门用户查询结果 - DeptId: {DeptId}, DeptName: {DeptName}, 用户数量（含子部门）: {UserCount}, 用户ID: {UserIds}",
                                deptId.Value, deptName ?? "(未知)", userIdList.Count, string.Join(", ", userIdList));

                            if (userIdList.Count == 0)
                            {
                                _logger?.LogWarning("部门及其子部门下都没有用户 - DeptId: {DeptId}, DeptName: {DeptName}",
                                    deptId.Value, deptName ?? "(未知)");
                            }

                            approverIds.AddRange(userIdList);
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
                            approverIds.AddRange(parentOrgUsers);
                        }
                    }
                    break;

                case "orgchild":
                case "下级部门":
                    var starter2 = await _userRep.GetByIdAsync(instance.StarterId);
                    if (starter2 != null && starter2.OrgId > 0)
                    {
                        var childOrgIds = await _orgService.GetChildIdListWithSelfById(starter2.OrgId);
                        foreach (var childOrgId in childOrgIds)
                        {
                            var childOrgUsers = await _userRep.AsQueryable()
                                .Where(u => u.OrgId == childOrgId && u.IsDelete == false)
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
            _logger?.LogError(ex, "获取审批人ID列表失败");
        }

        return approverIds.Distinct().ToList();
    }

    private async Task<long?> ResolveRoleIdAsync(string roleItem)
    {
        if (string.IsNullOrWhiteSpace(roleItem))
            return null;

        if (long.TryParse(roleItem, out var roleId))
        {
            var roleById = await _roleRep.GetFirstAsync(r => r.Id == roleId);
            if (roleById != null)
                return roleById.Id;
        }

        var roleByCode = await _roleRep.GetFirstAsync(r => r.Code == roleItem);
        return roleByCode?.Id;
    }
}