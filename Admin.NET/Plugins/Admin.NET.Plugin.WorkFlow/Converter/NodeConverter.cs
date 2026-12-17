// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// LogicFlow 节点转换器。
/// </summary>
public class NodeConverter
{
    private readonly ApprovalStrategyConverter _approvalConverter = new();

    public WorkflowDslNode Convert(LogicFlowNode node)
    {
        if (node == null) throw Oops.Bah("节点不能为空");

        var name = node.Text?.Value;
        var code = node.Properties.GetString("code") ?? node.Id;

        var workflowNode = new WorkflowDslNode
        {
            Id = node.Id,
            Code = code,
            Name = name,
            Type = ResolveNodeType(node.Type),
            Properties = BuildPropertyBag(node)
        };

        workflowNode.Approval = _approvalConverter.Convert(node.Properties);

        return workflowNode;
    }

    private static WorkflowDslNodeType ResolveNodeType(string? logicFlowType)
    {
        return logicFlowType switch
        {
            "start-node" => WorkflowDslNodeType.Start,
            "end-node" => WorkflowDslNodeType.End,
            "user-node" => WorkflowDslNodeType.UserTask,
            // 任务节点已移除，不再转换为ServiceTask（保留枚举值供设计器使用）
            "task-node" => WorkflowDslNodeType.Unknown,
            "sql-node" => WorkflowDslNodeType.SqlTask,
            "gateway-node" => WorkflowDslNodeType.Gateway,
            "parallel-node" => WorkflowDslNodeType.Gateway, // 并行网关也使用Gateway类型，通过parallelGroup属性区分
            _ => WorkflowDslNodeType.Unknown
        };
    }

    private static Dictionary<string, object?> BuildPropertyBag(LogicFlowNode node)
    {
        var bag = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["logicFlowType"] = node.Type,
            ["x"] = node.X,
            ["y"] = node.Y
        };

        if (node.Properties == null) return bag;

        foreach (var (key, value) in node.Properties)
        {
            bag[key] = value.ValueKind switch
            {
                System.Text.Json.JsonValueKind.String => value.GetString(),
                System.Text.Json.JsonValueKind.Number => value.TryGetInt64(out var longValue) ? longValue : value.GetDecimal(),
                System.Text.Json.JsonValueKind.True => true,
                System.Text.Json.JsonValueKind.False => false,
                _ => value.ToString()
            };
        }

        return bag;
    }
}