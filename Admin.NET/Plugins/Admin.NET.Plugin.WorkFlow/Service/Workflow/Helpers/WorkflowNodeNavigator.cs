// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任。

using Microsoft.Extensions.Logging;
using WorkflowCore.Interface;
using WorkflowCore.Models;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流节点导航器 - 负责节点查找和路径计算
/// </summary>
public class WorkflowNodeNavigator
{
    private readonly WorkflowCoreDslDefinition? _dslDefinition;
    private readonly ILogger? _logger;

    public WorkflowNodeNavigator(WorkflowCoreDslDefinition? dslDefinition, ILogger? logger = null)
    {
        _dslDefinition = dslDefinition;
        _logger = logger;
    }

    /// <summary>
    /// 检查下一个节点是否是结束节点
    /// </summary>
    public bool CheckNextNodeIsEnd(string currentNodeCode, IStepExecutionContext context)
    {
        if (_dslDefinition?.Nodes == null || _dslDefinition.Edges == null)
            return false;

        var currentNode = FindNodeByCode(currentNodeCode);
        if (currentNode == null)
            return false;

        var completedNodeCodes = GetCompletedNodeCodes(context);
        completedNodeCodes.Add(currentNodeCode);

        // 检查直接连接的节点
        var directOutgoingEdges = _dslDefinition.Edges.Where(e => e.SourceNodeId == currentNode.Id);
        foreach (var edge in directOutgoingEdges)
        {
            var targetNode = _dslDefinition.Nodes.FirstOrDefault(n => n.Id == edge.TargetNodeId);
            if (targetNode == null) continue;

            var targetCode = targetNode.Code ?? targetNode.Id;

            if (targetNode.Type == WorkflowDslNodeType.End)
                return true;

            // 有未完成的用户任务节点
            if (targetNode.Type == WorkflowDslNodeType.UserTask && !completedNodeCodes.Contains(targetCode))
                return false;
        }

        // BFS 查找结束节点
        return BfsCheckEndNode(currentNode.Id, completedNodeCodes);
    }

    /// <summary>
    /// 获取下一个节点信息
    /// </summary>
    public NextNodeInfo? GetNextNodeInfo(IStepExecutionContext context)
    {
        if (_dslDefinition?.Nodes == null || _dslDefinition.Edges == null)
            return null;

        var pointer = context.ExecutionPointer;

        // 从 ExecutionPointer 获取当前节点
        if (pointer != null && !string.IsNullOrWhiteSpace(pointer.EventKey) &&
            (pointer.Status == PointerStatus.WaitingForEvent || !pointer.EventPublished))
        {
            var currentNodeCode = WorkflowEventKeyHelper.ExtractNodeCode(pointer.EventKey);
            return new NextNodeInfo { IsParallelGateway = false, NodeCode = currentNodeCode };
        }

        // 从工作流数据获取
        var nodeCodeFromData = GetNodeCodeFromWorkflowData(context);
        if (!string.IsNullOrWhiteSpace(nodeCodeFromData))
            return new NextNodeInfo { IsParallelGateway = false, NodeCode = nodeCodeFromData };

        // 根据 DSL 定义查找
        return FindNextNodeFromDsl(context);
    }

    /// <summary>
    /// 查找下一个节点（支持并行网关检查）
    /// </summary>
    public NextNodeInfo? FindNextNodeWithParallelCheck(string currentNodeId, HashSet<string> completedNodeCodes, IStepExecutionContext? context = null)
    {
        if (_dslDefinition?.Nodes == null || _dslDefinition.Edges == null)
        {
            _logger?.LogWarning("[WorkflowNodeNavigator] DSL定义为空，无法查找下一个节点");
            return null;
        }

        _logger?.LogInformation("[WorkflowNodeNavigator] 开始查找下一个节点 - CurrentNodeId: {NodeId}, 已完成节点: [{Completed}]",
            currentNodeId, string.Join(", ", completedNodeCodes));

        var queue = new Queue<string>();
        var visited = new HashSet<string>();
        queue.Enqueue(currentNodeId);
        visited.Add(currentNodeId);

        while (queue.Count > 0)
        {
            var currentId = queue.Dequeue();
            var outgoingEdges = _dslDefinition.Edges.Where(e => e.SourceNodeId == currentId).ToList();

            _logger?.LogInformation("[WorkflowNodeNavigator] 处理节点 - NodeId: {NodeId}, 出边数: {OutEdgeCount}",
                currentId, outgoingEdges.Count);

            foreach (var currentEdge in outgoingEdges)
            {
                var targetNodeId = currentEdge.TargetNodeId;
                if (visited.Contains(targetNodeId))
                {
                    _logger?.LogDebug("[WorkflowNodeNavigator] 跳过已访问节点 - NodeId: {NodeId}", targetNodeId);
                    continue;
                }
                visited.Add(targetNodeId);

                var targetNode = _dslDefinition.Nodes.FirstOrDefault(n => n.Id == targetNodeId);
                if (targetNode == null)
                {
                    _logger?.LogWarning("[WorkflowNodeNavigator] 目标节点不存在 - NodeId: {NodeId}", targetNodeId);
                    continue;
                }

                var targetCode = targetNode.Code ?? targetNode.Id;
                _logger?.LogInformation("[WorkflowNodeNavigator] 检查目标节点 - NodeId: {NodeId}, NodeCode: {NodeCode}, Type: {Type}",
                    targetNodeId, targetCode, targetNode.Type);

                // 处理网关节点
                if (targetNode.Type == WorkflowDslNodeType.Gateway)
                {
                    _logger?.LogInformation("[WorkflowNodeNavigator] 发现网关节点 - NodeId: {NodeId}, NodeCode: {NodeCode}",
                        targetNodeId, targetCode);

                    var gatewayResult = HandleGatewayNode(targetNodeId, targetCode, completedNodeCodes, context);
                    if (gatewayResult != null)
                    {
                        _logger?.LogInformation("[WorkflowNodeNavigator] 网关节点处理完成 - NodeId: {NodeId}, Result: IsParallel={IsParallel}, NodeCode={NodeCode}",
                            targetNodeId, gatewayResult.IsParallelGateway, gatewayResult.NodeCode);
                        return gatewayResult;
                    }
                    _logger?.LogInformation("[WorkflowNodeNavigator] 网关节点继续遍历 - NodeId: {NodeId}", targetNodeId);
                    queue.Enqueue(targetNodeId);
                    continue;
                }

                // 用户任务节点
                if (targetNode.Type == WorkflowDslNodeType.UserTask && !completedNodeCodes.Contains(targetCode))
                {
                    _logger?.LogInformation("[WorkflowNodeNavigator] 找到用户任务节点 - NodeCode: {NodeCode}", targetCode);
                    return new NextNodeInfo { IsParallelGateway = false, NodeCode = targetCode };
                }

                // 继续遍历
                if (targetNode.Type != WorkflowDslNodeType.End)
                {
                    queue.Enqueue(targetNodeId);
                }
            }
        }

        _logger?.LogWarning("[WorkflowNodeNavigator] 未找到下一个节点 - StartNodeId: {NodeId}", currentNodeId);
        return null;
    }

    /// <summary>
    /// 查找所有并行用户任务节点
    /// </summary>
    public List<string> FindAllParallelUserTaskNodes(string currentNodeId, HashSet<string> completedNodeCodes)
    {
        if (_dslDefinition?.Nodes == null || _dslDefinition.Edges == null)
            return new List<string>();

        var result = new List<string>();
        var queue = new Queue<string>();
        var visited = new HashSet<string>();
        queue.Enqueue(currentNodeId);
        visited.Add(currentNodeId);

        while (queue.Count > 0)
        {
            var currentId = queue.Dequeue();
            var currentNode = _dslDefinition.Nodes.FirstOrDefault(n => n.Id == currentId);

            // 判断是否是并行网关（Gateway类型且出边没有条件表达式）
            var outgoingEdges = _dslDefinition.Edges.Where(e => e.SourceNodeId == currentId).ToList();
            var hasCondition = outgoingEdges.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression));
            var isParallelGateway = currentNode?.Type == WorkflowDslNodeType.Gateway && !hasCondition && outgoingEdges.Count > 1;

            foreach (var edge in outgoingEdges)
            {
                var targetNodeId = edge.TargetNodeId;
                if (visited.Contains(targetNodeId)) continue;
                visited.Add(targetNodeId);

                var targetNode = _dslDefinition.Nodes.FirstOrDefault(n => n.Id == targetNodeId);
                if (targetNode == null) continue;

                var targetCode = targetNode.Code ?? targetNode.Id;

                if (targetNode.Type == WorkflowDslNodeType.UserTask && !completedNodeCodes.Contains(targetCode))
                {
                    result.Add(targetCode);
                }

                // 并行网关：遍历所有分支
                if (isParallelGateway && targetNode.Type != WorkflowDslNodeType.End)
                {
                    queue.Enqueue(targetNodeId);
                }
                // 非并行网关（条件网关或普通节点）：只继续遍历，不展开所有分支
                else if (!isParallelGateway && targetNode.Type != WorkflowDslNodeType.End)
                {
                    // 对于条件网关，继续向下遍历找用户任务
                    if (targetNode.Type == WorkflowDslNodeType.Gateway || result.Count == 0)
                    {
                        queue.Enqueue(targetNodeId);
                    }
                }
            }
        }

        return result;
    }

    /// <summary>
    /// 获取已完成的节点编码集合
    /// </summary>
    public HashSet<string> GetCompletedNodeCodes(IStepExecutionContext context)
    {
        var completedNodeCodes = new HashSet<string>();

        if (context.Workflow.ExecutionPointers == null)
            return completedNodeCodes;

        foreach (var ep in context.Workflow.ExecutionPointers)
        {
            if (string.IsNullOrWhiteSpace(ep.EventKey)) continue;

            var isCompleted = ep.Status == PointerStatus.Complete ||
                             (ep.Status == PointerStatus.Running && ep.EventPublished);

            if (isCompleted)
            {
                var nodeCode = WorkflowEventKeyHelper.ExtractNodeCode(ep.EventKey);
                if (!string.IsNullOrWhiteSpace(nodeCode))
                    completedNodeCodes.Add(nodeCode);
            }
        }

        return completedNodeCodes;
    }

    /// <summary>
    /// 查找被驳回的节点编码
    /// </summary>
    public string? FindRejectedNodeCode(string currentNodeCode, IStepExecutionContext context)
    {
        if (_dslDefinition?.Nodes == null || _dslDefinition.Edges == null)
            return null;

        // 检查当前节点的下一个节点是否是结束节点
        var currentNode = FindNodeByCode(currentNodeCode);
        if (currentNode == null) return null;

        var outgoingEdges = _dslDefinition.Edges.Where(e => e.SourceNodeId == currentNode.Id).ToList();
        var currentNodeNextIsEnd = outgoingEdges.Any(e =>
        {
            var nextNode = _dslDefinition.Nodes.FirstOrDefault(n => n.Id == e.TargetNodeId);
            return nextNode?.Type == WorkflowDslNodeType.End;
        });

        if (!currentNodeNextIsEnd) return null;

        // 查找有下一个非结束节点的已完成节点
        if (context.Workflow.ExecutionPointers == null) return null;

        var completedPointers = context.Workflow.ExecutionPointers
            .Where(ep => !string.IsNullOrWhiteSpace(ep.EventKey) &&
                        ep.EventName == "StepComplete" &&
                        (ep.Status == PointerStatus.Complete ||
                         (ep.Status == PointerStatus.Running && ep.EventPublished)) &&
                        !ep.EventKey.Contains("END"))
            .OrderBy(ep => ep.StartTime)
            .ToList();

        foreach (var pointer in completedPointers)
        {
            var pointerNodeCode = WorkflowEventKeyHelper.ExtractNodeCode(pointer.EventKey);
            if (pointerNodeCode == currentNodeCode || string.IsNullOrWhiteSpace(pointerNodeCode))
                continue;

            if (HasNonEndNextNode(pointerNodeCode))
                return pointerNodeCode;
        }

        return null;
    }

    #region Private Methods

    private WorkflowDslNode? FindNodeByCode(string nodeCode)
    {
        return _dslDefinition?.Nodes?.FirstOrDefault(n =>
            (n.Code != null && n.Code == nodeCode) || n.Id == nodeCode);
    }

    private bool HasNonEndNextNode(string nodeCode)
    {
        var node = FindNodeByCode(nodeCode);
        if (node == null || _dslDefinition?.Edges == null)
            return false;

        var outgoingEdges = _dslDefinition.Edges.Where(e => e.SourceNodeId == node.Id);
        return outgoingEdges.Any(edge =>
        {
            var nextNode = _dslDefinition.Nodes?.FirstOrDefault(n => n.Id == edge.TargetNodeId);
            return nextNode != null && nextNode.Type != WorkflowDslNodeType.End;
        });
    }

    private bool BfsCheckEndNode(string startNodeId, HashSet<string> completedNodeCodes)
    {
        if (_dslDefinition?.Nodes == null || _dslDefinition.Edges == null)
            return false;

        var queue = new Queue<string>();
        var visited = new HashSet<string> { startNodeId };
        queue.Enqueue(startNodeId);

        while (queue.Count > 0)
        {
            var currentId = queue.Dequeue();
            var outgoingEdges = _dslDefinition.Edges.Where(e => e.SourceNodeId == currentId);

            foreach (var edge in outgoingEdges)
            {
                var targetNodeId = edge.TargetNodeId;
                if (visited.Contains(targetNodeId)) continue;
                visited.Add(targetNodeId);

                var targetNode = _dslDefinition.Nodes.FirstOrDefault(n => n.Id == targetNodeId);
                if (targetNode == null) continue;

                var targetCode = targetNode.Code ?? targetNode.Id;

                if (targetNode.Type == WorkflowDslNodeType.End)
                    return true;

                if (targetNode.Type == WorkflowDslNodeType.UserTask && !completedNodeCodes.Contains(targetCode))
                    continue;

                if (targetNode.Type != WorkflowDslNodeType.End)
                    queue.Enqueue(targetNodeId);
            }
        }

        return false;
    }

    private string? GetNodeCodeFromWorkflowData(IStepExecutionContext context)
    {
        if (context.Workflow.Data is Dictionary<string, object> data &&
            data.TryGetValue("CurrentNodeCode", out var nodeCodeObj))
        {
            return nodeCodeObj?.ToString();
        }

        if (context.Workflow.Data is WorkflowData workflowData &&
            workflowData.Variables.TryGetValue("CurrentNodeCode", out var nodeCodeVar))
        {
            return nodeCodeVar?.ToString();
        }

        return null;
    }

    private NextNodeInfo? FindNextNodeFromDsl(IStepExecutionContext context)
    {
        if (_dslDefinition?.Nodes == null || _dslDefinition.Edges == null)
            return null;

        var completedNodeCodes = GetCompletedNodeCodes(context);
        string? lastCompletedNodeId = null;

        var pointer = context.ExecutionPointer;
        if (pointer?.EventPublished == true && !string.IsNullOrWhiteSpace(pointer.EventKey))
        {
            var lastNodeCode = WorkflowEventKeyHelper.ExtractNodeCode(pointer.EventKey);
            if (!string.IsNullOrWhiteSpace(lastNodeCode))
            {
                completedNodeCodes.Add(lastNodeCode);
                var lastNode = FindNodeByCode(lastNodeCode);
                lastCompletedNodeId = lastNode?.Id;
            }
        }

        var searchStartNodeId = lastCompletedNodeId ??
            _dslDefinition.Nodes.FirstOrDefault(n => n.Type == WorkflowDslNodeType.Start)?.Id;

        if (searchStartNodeId == null) return null;

        return FindNextNodeWithParallelCheck(searchStartNodeId, completedNodeCodes, context);
    }

    private NextNodeInfo? HandleGatewayNode(string targetNodeId, string targetCode, HashSet<string> completedNodeCodes, IStepExecutionContext? context)
    {
        if (_dslDefinition?.Edges == null || _dslDefinition.Nodes == null)
            return null;

        var gatewayOutEdges = _dslDefinition.Edges.Where(e => e.SourceNodeId == targetNodeId).ToList();
        var outEdgeCount = gatewayOutEdges.Count;

        _logger?.LogInformation("[WorkflowNodeNavigator] 处理网关节点 - NodeId: {NodeId}, NodeCode: {NodeCode}, 出边数: {OutEdgeCount}",
            targetNodeId, targetCode, outEdgeCount);

        if (outEdgeCount == 0)
        {
            _logger?.LogWarning("[WorkflowNodeNavigator] 网关节点没有出边 - NodeId: {NodeId}", targetNodeId);
            return null;
        }

        // 汇聚网关
        if (outEdgeCount == 1)
        {
            var gatewayInEdges = _dslDefinition.Edges.Where(e => e.TargetNodeId == targetNodeId).ToList();
            _logger?.LogInformation("[WorkflowNodeNavigator] 汇聚网关检查 - NodeId: {NodeId}, 入边数: {InEdgeCount}",
                targetNodeId, gatewayInEdges.Count);

            if (gatewayInEdges.Count > 1)
            {
                var allBranchesCompleted = gatewayInEdges.All(inEdge =>
                {
                    // 向上递归查找分支中的用户任务节点是否已完成
                    return CheckBranchCompleted(inEdge.SourceNodeId, completedNodeCodes, new HashSet<string>());
                });

                if (!allBranchesCompleted)
                {
                    _logger?.LogInformation("[WorkflowNodeNavigator] 汇聚网关等待中 - NodeId: {NodeId}", targetNodeId);
                    return null;
                }
            }
            _logger?.LogInformation("[WorkflowNodeNavigator] 汇聚网关继续遍历 - NodeId: {NodeId}", targetNodeId);
            return null; // 继续遍历
        }

        // 判断并行网关还是条件网关
        var hasCondition = gatewayOutEdges.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression));

        _logger?.LogInformation("[WorkflowNodeNavigator] 网关类型判断 - NodeId: {NodeId}, 是否有条件: {HasCondition}, 出边详情: {Edges}",
            targetNodeId, hasCondition, string.Join(", ", gatewayOutEdges.Select(e => $"Target={e.TargetNodeId}, Condition='{e.ConditionExpression}'")));

        if (hasCondition)
        {
            // 条件网关
            _logger?.LogInformation("[WorkflowNodeNavigator] 识别为条件网关 - NodeId: {NodeId}", targetNodeId);
            return HandleConditionalGateway(gatewayOutEdges, completedNodeCodes, context);
        }

        // 并行网关
        _logger?.LogInformation("[WorkflowNodeNavigator] 识别为并行网关 - NodeId: {NodeId}", targetNodeId);
        var parallelNodes = FindAllParallelUserTaskNodes(targetNodeId, completedNodeCodes);
        if (parallelNodes.Count > 0)
        {
            _logger?.LogInformation("[WorkflowNodeNavigator] 并行网关找到节点 - NodeId: {NodeId}, 节点数: {Count}, 节点: {Nodes}",
                targetNodeId, parallelNodes.Count, string.Join(", ", parallelNodes));
            return new NextNodeInfo
            {
                IsParallelGateway = true,
                ParallelNodes = parallelNodes,
                NodeCode = targetCode
            };
        }

        _logger?.LogWarning("[WorkflowNodeNavigator] 并行网关未找到节点 - NodeId: {NodeId}", targetNodeId);
        return null;
    }

    private NextNodeInfo? HandleConditionalGateway(List<WorkflowDslEdge> gatewayOutEdges, HashSet<string> completedNodeCodes, IStepExecutionContext? context)
    {
        var formData = GetFormDataFromContext(context);

        _logger?.LogInformation("[WorkflowNodeNavigator] 处理条件网关 - 条件分支数: {Count}, 表单数据: {FormData}",
            gatewayOutEdges.Count, formData?.Substring(0, Math.Min(200, formData?.Length ?? 0)));

        // 分离有条件的边和默认边
        var conditionalEdges = gatewayOutEdges.Where(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)).ToList();
        var defaultEdge = gatewayOutEdges.FirstOrDefault(e => string.IsNullOrWhiteSpace(e.ConditionExpression));

        // 按顺序评估条件分支（找到第一个满足条件的就停止）
        foreach (var edge in conditionalEdges)
        {
            _logger?.LogInformation("[WorkflowNodeNavigator] 评估条件分支 - EdgeId: {EdgeId}, TargetNodeId: {TargetNodeId}, Condition: '{Condition}'",
                edge.Id, edge.TargetNodeId, edge.ConditionExpression);

            var conditionResult = ConditionExpressionEvaluator.Evaluate(edge.ConditionExpression, formData);

            _logger?.LogInformation("[WorkflowNodeNavigator] 条件表达式评估结果 - Expression: '{Expression}', Result: {Result}",
                edge.ConditionExpression, conditionResult);

            if (conditionResult)
            {
                _logger?.LogInformation("[WorkflowNodeNavigator] 条件分支满足，选择该分支 - EdgeId: {EdgeId}, TargetNodeId: {TargetNodeId}",
                    edge.Id, edge.TargetNodeId);

                var edgeTargetNode = _dslDefinition?.Nodes?.FirstOrDefault(n => n.Id == edge.TargetNodeId);
                if (edgeTargetNode != null)
                {
                    var edgeTargetCode = edgeTargetNode.Code ?? edgeTargetNode.Id;
                    if (edgeTargetNode.Type == WorkflowDslNodeType.UserTask && !completedNodeCodes.Contains(edgeTargetCode))
                    {
                        _logger?.LogInformation("[WorkflowNodeNavigator] 找到用户任务节点 - NodeCode: {NodeCode}", edgeTargetCode);
                        return new NextNodeInfo { IsParallelGateway = false, NodeCode = edgeTargetCode };
                    }
                }

                var nextNodeInfo = FindNextNodeWithParallelCheck(edge.TargetNodeId, completedNodeCodes, context);
                if (nextNodeInfo != null)
                {
                    _logger?.LogInformation("[WorkflowNodeNavigator] 找到下一个节点 - NodeCode: {NodeCode}", nextNodeInfo.NodeCode);
                    return nextNodeInfo;
                }
            }
        }

        // 默认路径
        if (defaultEdge != null)
        {
            _logger?.LogInformation("[WorkflowNodeNavigator] 所有条件都不满足，使用默认分支 - EdgeId: {EdgeId}, TargetNodeId: {TargetNodeId}",
                defaultEdge.Id, defaultEdge.TargetNodeId);

            var nextNodeInfo = FindNextNodeWithParallelCheck(defaultEdge.TargetNodeId, completedNodeCodes, context);
            if (nextNodeInfo != null)
            {
                _logger?.LogInformation("[WorkflowNodeNavigator] 默认分支找到下一个节点 - NodeCode: {NodeCode}", nextNodeInfo.NodeCode);
                return nextNodeInfo;
            }
        }
        else
        {
            _logger?.LogWarning("[WorkflowNodeNavigator] 条件网关未找到满足条件的分支且无默认分支");
        }

        return null;
    }

    private string? GetFormDataFromContext(IStepExecutionContext? context)
    {
        if (context == null)
        {
            _logger?.LogWarning("[WorkflowNodeNavigator] 上下文为空，无法获取表单数据");
            return null;
        }

        string? formData = null;

        if (context.Workflow.Data is Dictionary<string, object> dictData &&
            dictData.TryGetValue("FormData", out var formDataObj))
        {
            formData = formDataObj?.ToString();
            _logger?.LogInformation("[WorkflowNodeNavigator] 从Dictionary获取表单数据 - 长度: {Length}",
                formData?.Length ?? 0);
        }
        else if (context.Workflow.Data is WorkflowData workflowData &&
            workflowData.Variables.TryGetValue("FormData", out var formDataVar))
        {
            formData = formDataVar?.ToString();
            _logger?.LogInformation("[WorkflowNodeNavigator] 从WorkflowData获取表单数据 - 长度: {Length}",
                formData?.Length ?? 0);
        }
        else
        {
            _logger?.LogWarning("[WorkflowNodeNavigator] 无法从上下文中获取表单数据 - DataType: {DataType}",
                context.Workflow.Data?.GetType().Name ?? "null");

            // 尝试输出所有可用的键
            if (context.Workflow.Data is Dictionary<string, object> dict)
            {
                var keys = string.Join(", ", dict.Keys);
                _logger?.LogInformation("[WorkflowNodeNavigator] Dictionary中的键: {Keys}", keys);
            }
            else if (context.Workflow.Data is WorkflowData wfData)
            {
                var keys = string.Join(", ", wfData.Variables.Keys);
                _logger?.LogInformation("[WorkflowNodeNavigator] WorkflowData中的键: {Keys}", keys);
            }
        }

        return formData;
    }

    /// <summary>
    /// 检查分支是否已完成（向上递归查找用户任务节点）
    /// </summary>
    private bool CheckBranchCompleted(string nodeId, HashSet<string> completedNodeCodes, HashSet<string> visited)
    {
        if (visited.Contains(nodeId) || _dslDefinition?.Nodes == null || _dslDefinition.Edges == null)
            return true;

        visited.Add(nodeId);

        var node = _dslDefinition.Nodes.FirstOrDefault(n => n.Id == nodeId);
        if (node == null)
            return true;

        var nodeCode = node.Code ?? node.Id;

        // 如果是用户任务节点，检查是否已完成
        if (node.Type == WorkflowDslNodeType.UserTask)
        {
            return completedNodeCodes.Contains(nodeCode);
        }

        // 如果是开始节点或并行网关，认为已完成
        if (node.Type == WorkflowDslNodeType.Start)
            return true;

        // 如果是网关节点，检查其入边的分支
        if (node.Type == WorkflowDslNodeType.Gateway)
        {
            var inEdges = _dslDefinition.Edges.Where(e => e.TargetNodeId == nodeId).ToList();
            // 对于条件网关的入边，只需要有一个分支完成即可
            return inEdges.Any(e => CheckBranchCompleted(e.SourceNodeId, completedNodeCodes, visited));
        }

        // 其他节点类型，检查入边
        var nodeInEdges = _dslDefinition.Edges.Where(e => e.TargetNodeId == nodeId).ToList();
        return nodeInEdges.All(e => CheckBranchCompleted(e.SourceNodeId, completedNodeCodes, visited));
    }

    #endregion Private Methods
}