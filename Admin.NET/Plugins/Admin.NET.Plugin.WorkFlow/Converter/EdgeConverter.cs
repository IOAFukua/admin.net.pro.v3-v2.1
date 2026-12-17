// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

using Microsoft.Extensions.Logging;

/// <summary>
/// LogicFlow 边转换器。
/// </summary>
public class EdgeConverter
{
    private readonly ILogger<EdgeConverter>? _logger;

    public EdgeConverter(ILogger<EdgeConverter>? logger = null)
    {
        _logger = logger;
    }

    public WorkflowDslEdge Convert(LogicFlowEdge edge)
    {
        if (edge == null) throw Oops.Bah("连接线不能为空");

        // 调试日志：输出边的原始属性和条件表达式
        var conditionExpr = edge.Properties?.GetString("conditionExpression") ?? edge.Properties?.GetString("expression");
        var propertiesKeys = edge.Properties?.Keys != null ? string.Join(", ", edge.Properties.Keys) : "null";

        if (!string.IsNullOrWhiteSpace(conditionExpr))
        {
            _logger?.LogInformation("[EdgeConverter] 边转换 - ID: {EdgeId}, SourceNodeId: {SourceNodeId}, TargetNodeId: {TargetNodeId}, ConditionExpression: '{ConditionExpression}'",
                edge.Id, edge.SourceNodeId, edge.TargetNodeId, conditionExpr);
        }
        else if (edge.Properties != null && edge.Properties.Count > 0)
        {
            _logger?.LogWarning("[EdgeConverter] 边转换 - ID: {EdgeId}, SourceNodeId: {SourceNodeId}, TargetNodeId: {TargetNodeId}, 属性键: [{PropertiesKeys}], ConditionExpression: null",
                edge.Id, edge.SourceNodeId, edge.TargetNodeId, propertiesKeys);
        }
        else
        {
            _logger?.LogWarning("[EdgeConverter] 边转换 - ID: {EdgeId}, SourceNodeId: {SourceNodeId}, TargetNodeId: {TargetNodeId}, Properties 为 null",
                edge.Id, edge.SourceNodeId, edge.TargetNodeId);
        }

        return new WorkflowDslEdge
        {
            Id = edge.Id,
            SourceNodeId = edge.SourceNodeId,
            TargetNodeId = edge.TargetNodeId,
            ConditionExpression = conditionExpr
        };
    }
}