// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流实例查询服务
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 31, Description = "工作流实例查询")]
[Route("api/workflow")]
public class WorkflowInstanceQueryService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<WorkflowInstance> _instanceRep;
    private readonly SqlSugarRepository<WorkflowFlow> _flowRep;
    private readonly SqlSugarRepository<WorkflowFormRecord> _formRecordRep;
    private readonly SqlSugarRepository<WorkflowStepInstance> _stepInstanceRep;
    private readonly SqlSugarRepository<WorkflowTodo> _todoRep;
    private readonly SqlSugarRepository<WorkflowExecutionLog> _logRep;
    private readonly SqlSugarRepository<SysUser> _userRep;
    private readonly SqlSugarRepository<SysRole> _roleRep;
    private readonly SqlSugarRepository<SysOrg> _orgRep;
    private readonly ILogger<WorkflowInstanceQueryService> _logger;

    public WorkflowInstanceQueryService(
        SqlSugarRepository<WorkflowInstance> instanceRep,
        SqlSugarRepository<WorkflowFlow> flowRep,
        SqlSugarRepository<WorkflowFormRecord> formRecordRep,
        SqlSugarRepository<WorkflowStepInstance> stepInstanceRep,
        SqlSugarRepository<WorkflowTodo> todoRep,
        SqlSugarRepository<WorkflowExecutionLog> logRep,
        SqlSugarRepository<SysUser> userRep,
        SqlSugarRepository<SysRole> roleRep,
        SqlSugarRepository<SysOrg> orgRep,
        ILogger<WorkflowInstanceQueryService> logger)
    {
        _instanceRep = instanceRep;
        _flowRep = flowRep;
        _formRecordRep = formRecordRep;
        _stepInstanceRep = stepInstanceRep;
        _todoRep = todoRep;
        _logRep = logRep;
        _userRep = userRep;
        _roleRep = roleRep;
        _orgRep = orgRep;
        _logger = logger;
    }

    /// <summary>
    /// 获取工作流实例详情
    /// </summary>
    [HttpGet("getWorkflowInstance")]
    public async Task<WorkflowInstanceDetailOutput> GetWorkflowInstance([FromQuery] string instanceCode)
    {
        if (string.IsNullOrWhiteSpace(instanceCode))
            throw Oops.Bah("实例编码不能为空");

        var instance = await _instanceRep.AsQueryable()
                           .InnerJoin<WorkflowFlow>((i, f) => i.FlowId == f.Id)
                           .Where((i, f) => i.InstanceCode == instanceCode)
                           .Select((i, f) => new WorkflowInstanceDetailOutput
                           {
                               Id = i.Id,
                               InstanceCode = i.InstanceCode,
                               DefinitionId = i.DefinitionId,
                               WorkflowCode = i.WorkflowCode,
                               Version = i.Version,
                               Status = i.Status,
                               FlowId = i.FlowId,
                               FlowCode = i.FlowCode,
                               FlowName = f.Name,
                               StarterId = i.StarterId,
                               StarterName = i.StarterName,
                               StarterDeptName = i.StarterDeptName,
                               FormRecordId = i.FormRecordId,
                               CurrentStepInstanceId = i.CurrentStepInstanceId,
                               BusinessModule = i.BusinessModule,
                               BusinessId = i.BusinessId,
                               StartTime = i.StartTime,
                               CompleteTime = i.CompleteTime,
                               Remark = i.Remark,
                               BusinessData = i.BusinessData,
                               WorkflowData = i.WorkflowData
                           })
                           .FirstAsync()
                       ?? throw Oops.Bah("工作流实例不存在");

        // 补充查询表单记录
        if (instance.FormRecordId.HasValue)
        {
            var formRecord = await _formRecordRep.GetFirstAsync(fr => fr.Id == instance.FormRecordId.Value && fr.IsDelete == false);
            if (formRecord != null)
                instance.FormRecord = MapFormRecord(formRecord);
        }

        return instance;
    }

    /// <summary>
    /// 分页查询工作流实例
    /// </summary>
    [HttpPost("instances/page")]
    public async Task<SqlSugarPagedList<WorkflowInstanceOutput>> Page([FromBody] WorkflowInstancePageInput input)
    {
        return await _instanceRep.AsQueryable()
            .LeftJoin<WorkflowFlow>((i, f) => i.FlowId == f.Id)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                (i, f) => i.InstanceCode.Contains(input.Keyword.Trim()) || f.Name.Contains(input.Keyword.Trim()))
            .WhereIF(input.FlowId.HasValue, (i, f) => i.FlowId == input.FlowId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.WorkflowCode), (i, f) => i.WorkflowCode == input.WorkflowCode)
            .WhereIF(input.Status.HasValue, (i, f) => i.Status == input.Status)
            .WhereIF(input.StarterId.HasValue, (i, f) => i.StarterId == input.StarterId)
            .OrderBy((i, f) => i.StartTime, OrderByType.Desc)
            .Select((i, f) => new WorkflowInstanceOutput
            {
                Id = i.Id,
                InstanceCode = i.InstanceCode,
                DefinitionId = i.DefinitionId,
                WorkflowCode = i.WorkflowCode,
                Version = i.Version,
                Status = i.Status,
                FlowId = i.FlowId,
                FlowCode = i.FlowCode,
                FlowName = f.Name,
                FormRecordId = i.FormRecordId,
                StarterId = i.StarterId,
                StarterName = i.StarterName,
                StarterDeptName = i.StarterDeptName,
                CurrentStepInstanceId = i.CurrentStepInstanceId,
                StartTime = i.StartTime,
                CompleteTime = i.CompleteTime,
                Remark = i.BusinessData
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 获取我发起的流程
    /// </summary>
    [HttpPost("myInstances")]
    public async Task<SqlSugarPagedList<WorkflowInstanceOutput>> MyInstances([FromBody] WorkflowInstancePageInput input)
    {
        var (userId, _, _, _) = WorkflowUserHelper.GetCurrentUser();
        input.StarterId = userId;
        return await Page(input);
    }

    /// <summary>
    /// 获取工作流步骤列表
    /// </summary>
    [HttpGet("getWorkflowSteps")]
    public async Task<List<WorkflowStepOutput>> GetWorkflowSteps([FromQuery] string instanceCode)
    {
        if (string.IsNullOrWhiteSpace(instanceCode))
            throw Oops.Bah("实例编码不能为空");

        await ValidateInstanceExistsAsync(instanceCode);

        var steps = await _stepInstanceRep.GetListAsync(s => s.InstanceCode == instanceCode);
        if (steps == null || steps.Count == 0)
            return new List<WorkflowStepOutput>();

        var todos = await _todoRep.GetListAsync(t => t.InstanceCode == instanceCode);
        var stepOutputs = steps.Select(s => MapStepOutput(s, todos)).OrderBy(s => s.Sort).ToList();

        return BuildStepTree(stepOutputs);
    }

    /// <summary>
    /// 获取工作流执行日志
    /// </summary>
    [HttpGet("getWorkflowLogs")]
    public async Task<List<WorkflowExecutionLogOutput>> GetWorkflowLogs([FromQuery] string instanceCode)
    {
        if (string.IsNullOrWhiteSpace(instanceCode))
            throw Oops.Bah("实例编码不能为空");

        await ValidateInstanceExistsAsync(instanceCode);

        var logs = await _logRep.GetListAsync(l => l.InstanceCode == instanceCode);
        if (logs == null || logs.Count == 0)
            return new List<WorkflowExecutionLogOutput>();

        return logs.OrderByDescending(l => l.CreateTime).ThenByDescending(l => l.Id)
            .Select(l => new WorkflowExecutionLogOutput
            {
                Id = l.Id,
                InstanceId = l.InstanceId,
                InstanceCode = l.InstanceCode,
                StepId = l.StepId,
                StepCode = l.StepCode,
                FlowId = l.FlowId,
                FlowCode = l.FlowCode,
                WorkflowCode = l.WorkflowCode,
                ActionType = l.ActionType,
                OperatorId = l.OperatorId,
                OperatorName = l.OperatorName,
                ActionContent = l.ActionContent,
                ActionData = l.ActionData,
                Result = l.Result,
                ErrorMessage = l.ErrorMessage,
                CreateTime = l.CreateTime
            }).ToList();
    }

    /// <summary>
    /// 获取流程的全部节点信息（包括未执行的节点）
    /// </summary>
    [HttpGet("getAllFlowNodes")]
    public async Task<WorkflowAllNodesOutput> GetAllFlowNodes([FromQuery] string instanceCode)
    {
        if (string.IsNullOrWhiteSpace(instanceCode))
            throw Oops.Bah("实例编码不能为空");

        var instance = await ValidateInstanceExistsAsync(instanceCode);
        var flow = await _flowRep.GetByIdAsync(instance.FlowId)
                   ?? throw Oops.Bah("流程信息不存在");

        var allNodes = ParseFlowNodes(flow.FlowJson);
        await EnrichApproverNamesAsync(allNodes);

        var stepInstances = await _stepInstanceRep.GetListAsync(s => s.InstanceCode == instanceCode);
        var todos = await _todoRep.GetListAsync(t => t.InstanceCode == instanceCode);

        var executedSteps = stepInstances.Select(s => new WorkflowExecutedStepOutput
        {
            Id = s.Id,
            StepId = s.StepId,
            StepCode = s.StepCode,
            StepName = s.StepName,
            StepType = s.StepType,
            Status = s.Status,
            ApprovalMode = s.ApprovalMode,
            ApproverType = s.ApproverType,
            ApproverIds = s.ApproverIds,
            CurrentApproverId = s.CurrentApproverId,
            ApprovalComment = s.ApprovalComment,
            StartTime = s.StartTime,
            CompleteTime = s.CompleteTime,
            Todos = MapTodoInfos(todos.Where(t => t.StepInstanceId == s.Id))
        }).ToList();

        return new WorkflowAllNodesOutput
        {
            InstanceCode = instanceCode,
            FlowId = flow.Id,
            FlowName = flow.Name,
            FlowJson = flow.FlowJson,
            AllNodes = allNodes,
            ExecutedSteps = executedSteps
        };
    }

    #region 私有辅助方法

    /// <summary>
    /// 验证实例是否存在
    /// </summary>
    private async Task<WorkflowInstance> ValidateInstanceExistsAsync(string instanceCode)
    {
        return await _instanceRep.GetFirstAsync(i => i.InstanceCode == instanceCode)
               ?? throw Oops.Bah("工作流实例不存在");
    }

    /// <summary>
    /// 映射表单记录
    /// </summary>
    private static WorkflowFormRecordOutput MapFormRecord(WorkflowFormRecord fr)
    {
        return new WorkflowFormRecordOutput
        {
            Id = fr.Id,
            FormId = fr.FormId,
            FormCode = fr.FormCode,
            FormVersion = fr.FormVersion,
            FormName = fr.FormName,
            FormType = fr.FormType,
            SchemaJson = fr.SchemaJson,
            UiSchemaJson = fr.UiSchemaJson,
            RuleJson = fr.RuleJson,
            FormData = fr.FormData,
            SubmitTime = fr.SubmitTime,
            SubmitterName = fr.SubmitterName
        };
    }

    /// <summary>
    /// 映射步骤输出
    /// </summary>
    private static WorkflowStepOutput MapStepOutput(WorkflowStepInstance s, List<WorkflowTodo> todos)
    {
        return new WorkflowStepOutput
        {
            Id = s.Id,
            InstanceCode = s.InstanceCode,
            StepId = s.StepId,
            StepCode = s.StepCode,
            ParentStepId = s.ParentStepId,
            ParentStepCode = s.ParentStepCode,
            StepName = s.StepName,
            StepType = s.StepType,
            Status = s.Status,
            ApprovalMode = s.ApprovalMode,
            ApproverType = s.ApproverType,
            ApproverIds = s.ApproverIds,
            CurrentApproverId = s.CurrentApproverId,
            ApprovalComment = s.ApprovalComment,
            AutoPass = s.AutoPass,
            ParallelGroup = s.ParallelGroup,
            ExpectedCompleteTime = s.ExpectedCompleteTime,
            StartTime = s.StartTime,
            CompleteTime = s.CompleteTime,
            Sort = s.Sort,
            Todos = MapTodoInfos(todos.Where(t => t.StepInstanceId == s.Id))
        };
    }

    /// <summary>
    /// 映射待办信息
    /// </summary>
    private static List<WorkflowStepTodoInfo>? MapTodoInfos(IEnumerable<WorkflowTodo> todos)
    {
        var list = todos.Select(t => new WorkflowStepTodoInfo
        {
            TodoId = t.Id,
            TodoUserId = t.TodoUserId,
            TodoUserName = t.TodoUserName,
            Status = t.Status,
            TodoType = t.TodoType,
            HandleTime = t.HandleTime,
            HandleComment = t.HandleComment
        }).ToList();
        return list.Count > 0 ? list : null;
    }

    /// <summary>
    /// 构建步骤树形结构
    /// </summary>
    private static List<WorkflowStepOutput> BuildStepTree(List<WorkflowStepOutput> stepOutputs)
    {
        var rootSteps = new List<WorkflowStepOutput>();

        foreach (var step in stepOutputs)
        {
            if (!step.ParallelGroup.HasValue || string.IsNullOrWhiteSpace(step.ParentStepCode))
            {
                rootSteps.Add(step);
                continue;
            }

            var parent = stepOutputs.FirstOrDefault(s => s.StepCode == step.ParentStepCode);
            var siblingParallelNodes = stepOutputs.Where(s =>
                s.ParentStepCode == step.ParentStepCode && s.ParallelGroup.HasValue).ToList();

            if (parent != null && siblingParallelNodes.Count > 1)
            {
                parent.Children ??= new List<WorkflowStepOutput>();
                parent.Children.Add(step);
            }
            else
            {
                rootSteps.Add(step);
            }
        }

        rootSteps.Sort((a, b) => a.Sort.CompareTo(b.Sort));
        SortChildrenRecursive(rootSteps);
        return rootSteps;
    }

    /// <summary>
    /// 递归排序子节点
    /// </summary>
    private static void SortChildrenRecursive(List<WorkflowStepOutput>? steps)
    {
        if (steps == null || steps.Count == 0) return;
        foreach (var step in steps)
        {
            step.Children?.Sort((a, b) => a.Sort.CompareTo(b.Sort));
            SortChildrenRecursive(step.Children);
        }
    }

    /// <summary>
    /// 解析流程节点（按执行顺序拓扑排序）
    /// </summary>
    private List<WorkflowFlowNodeOutput> ParseFlowNodes(string? flowJson)
    {
        if (string.IsNullOrWhiteSpace(flowJson))
            return new List<WorkflowFlowNodeOutput>();

        try
        {
            var flowGraph = JsonSerializer.Deserialize<LogicFlowGraph>(flowJson);
            if (flowGraph?.Nodes == null)
                return new List<WorkflowFlowNodeOutput>();

            var parsedNodes = flowGraph.Nodes.Select(node => ParseFlowNode(node)).ToList();
            return SortNodesByExecutionOrder(parsedNodes, flowGraph.Edges);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[WorkflowInstanceQueryService] 解析 FlowJson 失败");
            return new List<WorkflowFlowNodeOutput>();
        }
    }

    /// <summary>
    /// 按执行顺序拓扑排序节点（从开始节点出发，沿边 BFS）
    /// </summary>
    private static List<WorkflowFlowNodeOutput> SortNodesByExecutionOrder(List<WorkflowFlowNodeOutput> nodes, List<LogicFlowEdge>? edges)
    {
        if (nodes.Count == 0 || edges == null || edges.Count == 0)
            return nodes;

        // 构建邻接表：sourceNodeId → [targetNodeId, ...]
        var adjacency = new Dictionary<string, List<string>>();
        foreach (var edge in edges)
        {
            if (string.IsNullOrWhiteSpace(edge.SourceNodeId) || string.IsNullOrWhiteSpace(edge.TargetNodeId))
                continue;

            if (!adjacency.ContainsKey(edge.SourceNodeId))
                adjacency[edge.SourceNodeId] = new List<string>();
            adjacency[edge.SourceNodeId].Add(edge.TargetNodeId);
        }

        // 构建 nodeId → node 映射
        var nodeMap = nodes.ToDictionary(n => n.NodeId, n => n);

        // 找到开始节点
        var startNode = nodes.FirstOrDefault(n =>
            string.Equals(n.NodeType, "start-node", StringComparison.OrdinalIgnoreCase));

        var sorted = new List<WorkflowFlowNodeOutput>();
        var visited = new HashSet<string>();

        // BFS 从开始节点出发
        if (startNode != null)
        {
            var queue = new Queue<string>();
            queue.Enqueue(startNode.NodeId);

            while (queue.Count > 0)
            {
                var currentId = queue.Dequeue();
                if (!visited.Add(currentId)) continue;

                if (nodeMap.TryGetValue(currentId, out var node))
                    sorted.Add(node);

                if (!adjacency.TryGetValue(currentId, out var neighbors)) continue;

                foreach (var neighborId in neighbors)
                {
                    if (!visited.Contains(neighborId))
                        queue.Enqueue(neighborId);
                }
            }
        }

        // 补充未被边引用的孤立节点（理论上不应该有，但做防御）
        foreach (var node in nodes)
        {
            if (!visited.Contains(node.NodeId))
                sorted.Add(node);
        }

        return sorted;
    }

    /// <summary>
    /// 解析单个流程节点
    /// </summary>
    private static WorkflowFlowNodeOutput ParseFlowNode(LogicFlowNode node)
    {
        var output = new WorkflowFlowNodeOutput
        {
            NodeId = node.Id,
            NodeType = node.Type,
            NodeText = node.Text?.Value ?? node.Type,
            X = node.X,
            Y = node.Y,
            Properties = node.Properties != null ? JsonSerializer.Serialize(node.Properties) : null
        };

        if (node.Properties == null) return output;

        if (node.Properties.TryGetValue("approvalMode", out var approvalMode))
            output.ApprovalMode = approvalMode.GetString();
        if (node.Properties.TryGetValue("approverType", out var approverType))
            output.ApproverType = approverType.GetString();
        if (node.Properties.TryGetValue("approverScope", out var approverScope))
            output.ApproverIds = approverScope.GetString();
        if (node.Properties.TryGetValue("deptIds", out var deptIds))
            output.DeptIds = deptIds.GetString();
        if (node.Properties.TryGetValue("roleIds", out var roleIds))
            output.RoleIds = roleIds.GetString();

        return output;
    }

    /// <summary>
    /// 批量查询并填充审批人名称
    /// </summary>
    private async Task EnrichApproverNamesAsync(List<WorkflowFlowNodeOutput> nodes)
    {
        var (userIds, roleIds, orgIds) = CollectApproverIds(nodes);
        if (userIds.Count == 0 && roleIds.Count == 0 && orgIds.Count == 0)
            return;

        var userDict = await GetUserNamesAsync(userIds);
        var roleDict = await GetRoleNamesAsync(roleIds);
        var orgDict = await GetOrgNamesAsync(orgIds);

        foreach (var node in nodes)
        {
            if (string.IsNullOrWhiteSpace(node.ApproverIds)) continue;
            node.ApproverNames = BuildApproverNames(node.ApproverIds, userDict, roleDict, orgDict);
        }
    }

    /// <summary>
    /// 收集审批人ID
    /// </summary>
    private static (HashSet<long> UserIds, HashSet<long> RoleIds, HashSet<long> OrgIds) CollectApproverIds(List<WorkflowFlowNodeOutput> nodes)
    {
        var userIds = new HashSet<long>();
        var roleIds = new HashSet<long>();
        var orgIds = new HashSet<long>();

        foreach (var node in nodes)
        {
            if (string.IsNullOrWhiteSpace(node.ApproverIds)) continue;

            foreach (var item in node.ApproverIds.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = item.Trim().Split(':');
                if (parts.Length != 2 || !long.TryParse(parts[1].Trim(), out var id)) continue;

                switch (parts[0].Trim().ToLower())
                {
                    case "user": userIds.Add(id); break;
                    case "role": roleIds.Add(id); break;
                    case "dept":
                    case "org": orgIds.Add(id); break;
                }
            }
        }

        return (userIds, roleIds, orgIds);
    }

    private async Task<Dictionary<long, string>> GetUserNamesAsync(HashSet<long> ids)
    {
        if (ids.Count == 0) return new Dictionary<long, string>();
        var users = await _userRep.AsQueryable().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.RealName, u.Account }).ToListAsync();
        return users.ToDictionary(u => u.Id, u => !string.IsNullOrWhiteSpace(u.RealName) ? u.RealName : u.Account ?? $"用户{u.Id}");
    }

    private async Task<Dictionary<long, string>> GetRoleNamesAsync(HashSet<long> ids)
    {
        if (ids.Count == 0) return new Dictionary<long, string>();
        var roles = await _roleRep.AsQueryable().Where(r => ids.Contains(r.Id)).Select(r => new { r.Id, r.Name }).ToListAsync();
        return roles.ToDictionary(r => r.Id, r => r.Name ?? $"角色{r.Id}");
    }

    private async Task<Dictionary<long, string>> GetOrgNamesAsync(HashSet<long> ids)
    {
        if (ids.Count == 0) return new Dictionary<long, string>();
        var orgs = await _orgRep.AsQueryable().Where(o => ids.Contains(o.Id)).Select(o => new { o.Id, o.Name }).ToListAsync();
        return orgs.ToDictionary(o => o.Id, o => o.Name ?? $"部门{o.Id}");
    }

    /// <summary>
    /// 构建审批人名称字符串
    /// </summary>
    private static string? BuildApproverNames(string approverIds, Dictionary<long, string> userDict, Dictionary<long, string> roleDict, Dictionary<long, string> orgDict)
    {
        var names = new List<string>();

        foreach (var item in approverIds.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = item.Trim().Split(':');
            if (parts.Length != 2 || !long.TryParse(parts[1].Trim(), out var id)) continue;

            string? name = parts[0].Trim().ToLower() switch
            {
                "user" => userDict.GetValueOrDefault(id),
                "role" => roleDict.GetValueOrDefault(id),
                "dept" or "org" => orgDict.GetValueOrDefault(id),
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(name))
                names.Add(name);
        }

        return names.Count > 0 ? string.Join("、", names) : null;
    }

    #endregion 私有辅助方法
}