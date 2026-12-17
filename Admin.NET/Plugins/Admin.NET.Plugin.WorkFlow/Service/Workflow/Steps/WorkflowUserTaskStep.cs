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
/// 工作流用户任务节点步骤
/// </summary>
public class WorkflowUserTaskStep : StepBodyAsync
{
    private readonly ILogger<WorkflowUserTaskStep> _logger;
    private readonly WorkflowStepEventPublisher _eventPublisher;

    public string WorkflowCode { get; set; } = string.Empty;
    public WorkflowCoreDslDefinition? DslDefinition { get; set; }

    private WorkflowNodeNavigator? _navigator;

    public WorkflowUserTaskStep(ILogger<WorkflowUserTaskStep> logger)
    {
        _logger = logger;
        _eventPublisher = new WorkflowStepEventPublisher(App.GetService<ILogger<WorkflowStepEventPublisher>>());
    }

    public override async Task<ExecutionResult> RunAsync(IStepExecutionContext context)
    {
        try
        {
            _navigator = new WorkflowNodeNavigator(DslDefinition, _logger);
            var instanceCode = GetInstanceCode(context);

            if (string.IsNullOrWhiteSpace(instanceCode))
                return ExecutionResult.Next();

            var pointer = context.ExecutionPointer;

            // 处理等待事件状态
            var waitResult = HandleWaitingForEvent(context, pointer, instanceCode);
            if (waitResult != null)
                return waitResult;

            // 处理已发布事件
            var eventResult = await HandleEventPublishedAsync(context, pointer, instanceCode);
            if (eventResult != null)
                return eventResult;

            // 查找下一个节点
            return await FindAndProcessNextNodeAsync(context, instanceCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WorkflowUserTaskStep] 执行失败 - WorkflowId: {WorkflowId}", context.Workflow.Id);
            throw;
        }
    }

    #region 事件处理

    /// <summary>
    /// 处理等待事件状态
    /// </summary>
    private ExecutionResult? HandleWaitingForEvent(IStepExecutionContext context, ExecutionPointer? pointer, string instanceCode)
    {
        if (pointer == null || pointer.Status != PointerStatus.WaitingForEvent || string.IsNullOrWhiteSpace(pointer.EventKey))
            return null;

        if (pointer.EventPublished)
            return null; // 事件已发布，继续处理

        // WorkflowComplete 事件
        if (pointer.EventKey.Contains("END") && pointer.EventName == "WorkflowComplete")
        {
            if (context.Workflow.Status == WorkflowStatus.Complete)
                return ExecutionResult.Next();
            return ExecutionResult.WaitForEvent("WorkflowComplete", pointer.EventKey, DateTime.Now);
        }

        // TaskComplete 事件
        if (pointer.EventName == "TaskComplete")
            return ExecutionResult.WaitForEvent("TaskComplete", pointer.EventKey, DateTime.Now);

        // StepComplete 事件 - 检查驳回重置
        if (pointer.EventName == "StepComplete")
        {
            var rejectedNodeCode = _navigator?.FindRejectedNodeCode(
                WorkflowEventKeyHelper.ExtractNodeCode(pointer.EventKey) ?? "", context);
            if (!string.IsNullOrWhiteSpace(rejectedNodeCode))
            {
                pointer.EventKey = WorkflowEventKeyHelper.Build(instanceCode, rejectedNodeCode);
                pointer.EventPublished = true;
                pointer.Status = PointerStatus.Running;
                return null; // 继续处理
            }
            return ExecutionResult.WaitForEvent(pointer.EventName, pointer.EventKey, DateTime.Now);
        }

        if (!string.IsNullOrWhiteSpace(pointer.EventName))
            return ExecutionResult.WaitForEvent(pointer.EventName, pointer.EventKey, DateTime.Now);

        return null;
    }

    /// <summary>
    /// 处理已发布事件
    /// </summary>
    private async Task<ExecutionResult?> HandleEventPublishedAsync(IStepExecutionContext context, ExecutionPointer? pointer, string instanceCode)
    {
        if (pointer == null || !pointer.EventPublished)
            return null;

        var completedNodeCode = GetCompletedNodeCode(context, pointer);
        if (string.IsNullOrWhiteSpace(completedNodeCode))
            return null;

        // 检查是否到达结束节点
        if (_navigator?.CheckNextNodeIsEnd(completedNodeCode, context) == true)
        {
            return await HandleWorkflowEndAsync(context, instanceCode);
        }

        // 检查并行分支
        var parallelCheckResult = await CheckParallelBranchesWithJoinAsync(context, completedNodeCode, instanceCode);
        if (parallelCheckResult != null)
            return parallelCheckResult;

        return null;
    }

    /// <summary>
    /// 获取已完成节点编码
    /// </summary>
    private string? GetCompletedNodeCode(IStepExecutionContext context, ExecutionPointer pointer)
    {
        if (!string.IsNullOrWhiteSpace(pointer.EventKey))
            return WorkflowEventKeyHelper.ExtractNodeCode(pointer.EventKey);

        // 从 ExecutionPointers 查找
        var eventName = pointer.EventName;
        if (string.IsNullOrWhiteSpace(eventName))
            return null;

        var completedPointer = context.Workflow.ExecutionPointers?
            .Where(ep => (ep.Status == PointerStatus.Complete ||
                         (ep.Status == PointerStatus.Running && ep.EventPublished && ep.EventName == eventName)) &&
                        !string.IsNullOrWhiteSpace(ep.EventKey) && ep.EventName == eventName)
            .OrderByDescending(ep => ep.StartTime)
            .FirstOrDefault();

        return completedPointer != null ? WorkflowEventKeyHelper.ExtractNodeCode(completedPointer.EventKey) : null;
    }

    /// <summary>
    /// 处理工作流结束
    /// </summary>
    private async Task<ExecutionResult> HandleWorkflowEndAsync(IStepExecutionContext context, string instanceCode)
    {
        if (context.Workflow.Status == WorkflowStatus.Complete)
            return ExecutionResult.Next();

        if (!WorkflowStepEventPublisher.IsWorkflowCompleteEventProcessed(context.Workflow))
        {
            await _eventPublisher.PublishWorkflowCompleteEventAsync(instanceCode);
        }

        if (context.Workflow.Status == WorkflowStatus.Complete)
            return ExecutionResult.Next();

        var completeEventKey = WorkflowEventKeyHelper.Build(instanceCode, "END");
        return ExecutionResult.WaitForEvent("WorkflowComplete", completeEventKey, DateTime.Now);
    }

    /// <summary>
    /// 检查并行分支是否都已完成，如果全部完成则流转到汇聚后的节点
    /// </summary>
    private async Task<ExecutionResult?> CheckParallelBranchesWithJoinAsync(IStepExecutionContext context, string completedNodeCode, string instanceCode)
    {
        if (DslDefinition?.Nodes == null || DslDefinition.Edges == null)
            return null;

        var currentNode = DslDefinition.Nodes.FirstOrDefault(n =>
            (n.Code != null && n.Code == completedNodeCode) || n.Id == completedNodeCode);
        if (currentNode == null)
            return null;

        // 向上递归查找并行网关祖先
        var parallelGateway = FindParallelGatewayAncestor(currentNode.Id, new HashSet<string>());
        if (parallelGateway == null)
        {
            _logger.LogDebug("[WorkflowUserTaskStep] 未找到并行网关祖先 - NodeCode: {NodeCode}", completedNodeCode);
            return null;
        }

        // 获取已完成的节点（包括当前刚完成的）
        var completedBranches = _navigator?.GetCompletedNodeCodes(context) ?? new HashSet<string>();
        completedBranches.Add(completedNodeCode);

        // 查找并行网关下所有需要完成的用户任务节点（排除已完成的）
        var allParallelBranches = _navigator?.FindAllParallelUserTaskNodes(parallelGateway.Id, new HashSet<string>()) ?? new List<string>();

        _logger.LogInformation("[WorkflowUserTaskStep] 并行分支检查 - 网关: {GatewayId}, 所有分支: [{Branches}], 已完成: [{Completed}]",
            parallelGateway.Id,
            string.Join(", ", allParallelBranches),
            string.Join(", ", completedBranches));

        if (allParallelBranches.Count <= 1)
            return null;

        // 检查并行分支中有多少已完成
        var completedParallelCount = allParallelBranches.Count(b => completedBranches.Contains(b));

        if (completedParallelCount < allParallelBranches.Count)
        {
            // 还有分支未完成，等待
            _logger.LogInformation("[WorkflowUserTaskStep] 并行分支等待中 - 已完成: {Completed}/{Total}", completedParallelCount, allParallelBranches.Count);
            return ExecutionResult.Persist(new object());
        }

        // 所有并行分支都已完成，查找汇聚节点后的下一个节点
        _logger.LogInformation("[WorkflowUserTaskStep] 并行分支全部完成，查找汇聚后节点");
        var joinNodeCode = FindParallelJoinNextNode(parallelGateway.Id);
        if (!string.IsNullOrWhiteSpace(joinNodeCode))
        {
            _logger.LogInformation("[WorkflowUserTaskStep] 找到汇聚后节点: {NodeCode}，开始流转", joinNodeCode);
            return await HandleSingleNodeAsync(context, instanceCode, joinNodeCode);
        }

        _logger.LogWarning("[WorkflowUserTaskStep] 未找到汇聚后节点");
        return null;
    }

    /// <summary>
    /// 查找并行汇聚节点后的下一个节点
    /// </summary>
    private string? FindParallelJoinNextNode(string parallelGatewayId)
    {
        if (DslDefinition?.Nodes == null || DslDefinition.Edges == null)
            return null;

        // 查找并行网关的所有分支的终点，它们应该汇聚到同一个节点
        var parallelOutEdges = DslDefinition.Edges.Where(e => e.SourceNodeId == parallelGatewayId).ToList();

        foreach (var edge in parallelOutEdges)
        {
            // 沿着每个分支向下查找，直到找到汇聚点（Gateway类型且有多个入边）
            var joinNode = FindJoinNodeInBranch(edge.TargetNodeId, new HashSet<string>());
            if (joinNode != null)
            {
                // 找到汇聚节点后，获取其下一个节点
                var nextEdge = DslDefinition.Edges.FirstOrDefault(e => e.SourceNodeId == joinNode.Id);
                if (nextEdge != null)
                {
                    var nextNode = DslDefinition.Nodes.FirstOrDefault(n => n.Id == nextEdge.TargetNodeId);
                    return nextNode?.Code ?? nextNode?.Id;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 沿分支查找汇聚节点
    /// </summary>
    private WorkflowDslNode? FindJoinNodeInBranch(string nodeId, HashSet<string> visited)
    {
        if (visited.Contains(nodeId) || DslDefinition?.Nodes == null || DslDefinition.Edges == null)
            return null;

        visited.Add(nodeId);

        var node = DslDefinition.Nodes.FirstOrDefault(n => n.Id == nodeId);
        if (node == null)
            return null;

        // 检查是否是汇聚节点（Gateway类型且有多个入边）
        if (node.Type == WorkflowDslNodeType.Gateway)
        {
            var inEdges = DslDefinition.Edges.Count(e => e.TargetNodeId == nodeId);
            if (inEdges > 1)
                return node;
        }

        // 继续向下查找
        var outEdges = DslDefinition.Edges.Where(e => e.SourceNodeId == nodeId).ToList();
        foreach (var edge in outEdges)
        {
            var result = FindJoinNodeInBranch(edge.TargetNodeId, visited);
            if (result != null)
                return result;
        }

        return null;
    }

    /// <summary>
    /// 向上递归查找并行网关祖先节点
    /// </summary>
    private WorkflowDslNode? FindParallelGatewayAncestor(string nodeId, HashSet<string> visited)
    {
        if (visited.Contains(nodeId) || DslDefinition?.Nodes == null || DslDefinition.Edges == null)
            return null;

        visited.Add(nodeId);

        var incomingEdges = DslDefinition.Edges.Where(e => e.TargetNodeId == nodeId).ToList();
        if (!incomingEdges.Any())
            return null;

        foreach (var edge in incomingEdges)
        {
            var parentNode = DslDefinition.Nodes.FirstOrDefault(n => n.Id == edge.SourceNodeId);
            if (parentNode == null)
                continue;

            // 检查是否是并行网关（Gateway类型且出边没有条件表达式）
            if (parentNode.Type == WorkflowDslNodeType.Gateway)
            {
                var parentOutEdges = DslDefinition.Edges.Where(e => e.SourceNodeId == parentNode.Id).ToList();
                var hasCondition = parentOutEdges.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression));

                // 并行网关：多个出边且没有条件
                if (!hasCondition && parentOutEdges.Count > 1)
                    return parentNode;
            }

            // 继续向上查找
            var ancestor = FindParallelGatewayAncestor(parentNode.Id, visited);
            if (ancestor != null)
                return ancestor;
        }

        return null;
    }

    #endregion 事件处理

    #region 节点处理

    /// <summary>
    /// 查找并处理下一个节点
    /// </summary>
    private async Task<ExecutionResult> FindAndProcessNextNodeAsync(IStepExecutionContext context, string instanceCode)
    {
        var nextNodeInfo = _navigator?.GetNextNodeInfo(context);
        if (nextNodeInfo == null || string.IsNullOrWhiteSpace(nextNodeInfo.NodeCode))
        {
            // 没有下一个节点，发布完成事件
            if (!WorkflowStepEventPublisher.IsWorkflowCompleteEventPublished(context.Workflow))
            {
                await _eventPublisher.PublishWorkflowCompleteEventAsync(instanceCode);
            }

            if (context.Workflow.Status == WorkflowStatus.Complete)
                return ExecutionResult.Next();

            var completeEventKey = WorkflowEventKeyHelper.Build(instanceCode, "END");
            return ExecutionResult.WaitForEvent("WorkflowComplete", completeEventKey, DateTime.Now);
        }

        // 处理并行网关
        if (nextNodeInfo.IsParallelGateway && nextNodeInfo.ParallelNodes?.Count > 0)
        {
            return await HandleParallelGatewayAsync(context, instanceCode, nextNodeInfo);
        }

        // 处理单节点
        return await HandleSingleNodeAsync(context, instanceCode, nextNodeInfo.NodeCode);
    }

    /// <summary>
    /// 处理并行网关
    /// </summary>
    private async Task<ExecutionResult> HandleParallelGatewayAsync(IStepExecutionContext context, string instanceCode, NextNodeInfo nextNodeInfo)
    {
        var todoService = App.GetRequiredService<IWorkflowTodoService>();

        foreach (var nodeCode in nextNodeInfo.ParallelNodes!)
        {
            try
            {
                await todoService.CreateStepTodosAsync(instanceCode, nodeCode, context.Step.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[WorkflowUserTaskStep] 创建并行节点待办失败 - NodeCode: {NodeCode}", nodeCode);
            }
        }

        // 保存并行节点信息
        SaveParallelNodesToWorkflowData(context, nextNodeInfo.ParallelNodes!);

        var firstNodeCode = nextNodeInfo.ParallelNodes!.First();
        var eventKey = WorkflowEventKeyHelper.Build(instanceCode, firstNodeCode);
        return ExecutionResult.WaitForEvent("StepComplete", eventKey, DateTime.Now);
    }

    /// <summary>
    /// 处理单节点
    /// </summary>
    private async Task<ExecutionResult> HandleSingleNodeAsync(IStepExecutionContext context, string instanceCode, string nextNodeCode)
    {
        var nextEventKey = WorkflowEventKeyHelper.Build(instanceCode, nextNodeCode);
        var nextNodeType = GetNodeType(nextNodeCode);

        if (nextNodeType == WorkflowDslNodeType.UserTask)
        {
            try
            {
                var todoService = App.GetRequiredService<IWorkflowTodoService>();
                await todoService.CreateStepTodosAsync(instanceCode, nextNodeCode, context.Step.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[WorkflowUserTaskStep] 创建待办失败 - NodeCode: {NodeCode}", nextNodeCode);
            }

            // 更新执行指针状态
            if (context.ExecutionPointer != null)
            {
                context.ExecutionPointer.EventName = "StepComplete";
                context.ExecutionPointer.EventKey = nextEventKey;
                context.ExecutionPointer.EventPublished = false;
                context.ExecutionPointer.Status = PointerStatus.WaitingForEvent;
            }
        }

        return ExecutionResult.WaitForEvent("StepComplete", nextEventKey, DateTime.Now);
    }

    #endregion 节点处理

    #region 辅助方法

    private string? GetInstanceCode(IStepExecutionContext context)
    {
        if (context.Workflow.Data is Dictionary<string, object> data &&
            data.TryGetValue("InstanceCode", out var instanceCodeObj))
        {
            return instanceCodeObj?.ToString();
        }

        if (context.Workflow.Data is WorkflowData workflowData)
            return workflowData.InstanceCode;

        return context.Workflow.Reference;
    }

    private WorkflowDslNodeType GetNodeType(string nodeCode)
    {
        if (DslDefinition?.Nodes == null)
            return WorkflowDslNodeType.UserTask;

        var node = DslDefinition.Nodes.FirstOrDefault(n =>
            (n.Code != null && n.Code == nodeCode) || n.Id == nodeCode);
        return node?.Type ?? WorkflowDslNodeType.UserTask;
    }

    private void SaveParallelNodesToWorkflowData(IStepExecutionContext context, List<string> parallelNodes)
    {
        var parallelNodesStr = string.Join(",", parallelNodes);

        if (context.Workflow.Data is Dictionary<string, object> dictData)
        {
            dictData["ParallelNodes"] = parallelNodesStr;
        }
        else if (context.Workflow.Data is WorkflowData workflowData)
        {
            workflowData.Variables["ParallelNodes"] = parallelNodesStr;
        }
    }

    #endregion 辅助方法
}