// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任。

using WorkflowCore.Interface;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 动态工作流实现
/// </summary>
internal class DynamicWorkflow : IWorkflow<WorkflowData>
{
    private readonly string _workflowCode;
    private readonly WorkflowCoreDslDefinition _dslDefinition;

    public DynamicWorkflow(string workflowCode, WorkflowCoreDslDefinition dslDefinition)
    {
        _workflowCode = workflowCode;
        _dslDefinition = dslDefinition;
    }

    public string Id => _workflowCode;
    public int Version => _dslDefinition.Version;

    public void Build(IWorkflowBuilder<WorkflowData> builder)
    {
        // 根据 DSL 定义构建工作流
        // 使用简化的线性流程：开始 -> 用户任务 -> 结束
        // 实际流程推进通过事件机制控制

        var startNodeExists = _dslDefinition.Nodes.Any(n => n.Type == WorkflowDslNodeType.Start);
        if (!startNodeExists)
            throw Oops.Bah("未找到开始节点，无法启动流程。");

        var endNodeExists = _dslDefinition.Nodes.Any(n => n.Type == WorkflowDslNodeType.End);
        if (!endNodeExists)
            throw Oops.Bah("未找到结束节点，无法结束流程。");

        var userTaskNodes = _dslDefinition.Nodes.Where(n => n.Type == WorkflowDslNodeType.UserTask).ToList();
        if (userTaskNodes == null || userTaskNodes.Count < 1)
            throw Oops.Bah("未找到审批节点，流程无效。");
        foreach (var userTaskNode in userTaskNodes)
        {
            if (string.IsNullOrWhiteSpace(userTaskNode.Approval.ApproverScope))
                throw Oops.Bah("审批节点未配置：" + userTaskNode.Code);
        }

        if (_dslDefinition.Edges.Count < 2)
            throw Oops.Bah("节点关系不完整，流程无效。");

        // 构建工作流步骤（简化版本，使用事件驱动）
        var workflowBuilder = builder.StartWith<WorkflowStartStep>()
            .Input(step => step.WorkflowCode, data => _workflowCode)
            .Input(step => step.DslDefinition, data => _dslDefinition);

        // 添加用户任务步骤（通过事件触发）
        workflowBuilder.Then<WorkflowUserTaskStep>()
            .Input(step => step.WorkflowCode, data => _workflowCode)
            .Input(step => step.DslDefinition, data => _dslDefinition);

        // 添加结束步骤
        workflowBuilder.Then<WorkflowEndStep>();
    }
}