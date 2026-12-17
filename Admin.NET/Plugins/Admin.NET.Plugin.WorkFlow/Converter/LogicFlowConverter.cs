// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

using Microsoft.Extensions.Logging;
using System.Text.Json;

/// <summary>
/// LogicFlow → WorkflowCore DSL 转换器。
/// </summary>
public interface ILogicFlowConverter
{
    LogicFlowConvertResult Convert(string logicFlowJson, WorkflowDslMetadata metadata);
}

/// <summary>
/// 默认转换器实现。
/// </summary>
public class LogicFlowConverter : ILogicFlowConverter, ISingleton
{
    private static readonly JsonSerializerOptions DeserializeOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    private static readonly JsonSerializerOptions SerializeOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly NodeConverter _nodeConverter;
    private readonly EdgeConverter _edgeConverter;

    private readonly ILogger<LogicFlowConverter>? _logger;

    public LogicFlowConverter(ILogger<LogicFlowConverter>? logger = null)
    {
        _logger = logger;
        _nodeConverter = new NodeConverter();
        // 如果 logger 不为空，尝试获取 EdgeConverter 的 logger，否则传入 null
        ILogger<EdgeConverter>? edgeLogger = null;
        try
        {
            edgeLogger = _logger != null ? App.GetService<ILogger<EdgeConverter>>() : null;
        }
        catch
        {
            // 如果获取失败，使用 null（可选日志）
        }
        _edgeConverter = new EdgeConverter(edgeLogger);
    }

    public LogicFlowConvertResult Convert(string logicFlowJson, WorkflowDslMetadata metadata)
    {
        if (string.IsNullOrWhiteSpace(logicFlowJson))
            throw Oops.Bah("LogicFlow 图数据不能为空");

        LogicFlowGraph graph;
        try
        {
            graph = JsonSerializer.Deserialize<LogicFlowGraph>(logicFlowJson, DeserializeOptions) ?? new LogicFlowGraph();
        }
        catch (JsonException ex)
        {
            throw Oops.Bah($"LogicFlow 图数据解析失败：{ex.Message}");
        }

        var definition = new WorkflowCoreDslDefinition
        {
            WorkflowCode = metadata.WorkflowCode,
            FlowCode = metadata.FlowCode,
            FlowName = metadata.FlowName,
            Version = metadata.Version
        };

        ConvertNodes(graph, definition);
        ConvertEdges(graph, definition);
        Validate(definition);

        var json = JsonSerializer.Serialize(definition, SerializeOptions);

        return new LogicFlowConvertResult
        {
            Definition = definition,
            DslJson = json
        };
    }

    private void ConvertNodes(LogicFlowGraph graph, WorkflowCoreDslDefinition definition)
    {
        foreach (var node in graph.Nodes)
        {
            var converted = _nodeConverter.Convert(node);
            definition.Nodes.Add(converted);
        }

        definition.StartNodeId = definition.Nodes.FirstOrDefault(n => n.Type == WorkflowDslNodeType.Start)?.Id;
    }

    private void ConvertEdges(LogicFlowGraph graph, WorkflowCoreDslDefinition definition)
    {
        foreach (var edge in graph.Edges)
        {
            var converted = _edgeConverter.Convert(edge);
            definition.Edges.Add(converted);

            // 调试日志：输出边的条件表达式
            if (!string.IsNullOrWhiteSpace(converted.ConditionExpression))
            {
                _logger?.LogInformation("[LogicFlowConverter] 边转换成功 - ID: {EdgeId}, SourceNodeId: {SourceNodeId}, TargetNodeId: {TargetNodeId}, ConditionExpression: '{ConditionExpression}'",
                    converted.Id, converted.SourceNodeId, converted.TargetNodeId, converted.ConditionExpression);
            }
        }
    }

    private static void Validate(WorkflowCoreDslDefinition definition)
    {
        var startNodeExists = definition.Nodes.Any(n => n.Type == WorkflowDslNodeType.Start);
        if (!startNodeExists)
            definition.Warnings.Add("未找到开始节点，无法启动流程。");

        var endNodeExists = definition.Nodes.Any(n => n.Type == WorkflowDslNodeType.End);
        if (!endNodeExists)
            definition.Warnings.Add("未找到结束节点，无法结束流程。");

        var userTaskNodes = definition.Nodes.Where(n => n.Type == WorkflowDslNodeType.UserTask).ToList();
        if (userTaskNodes == null || userTaskNodes.Count < 1)
            definition.Warnings.Add("未找到审批节点，流程无效。");
        foreach (var userTaskNode in userTaskNodes)
        {
            if (string.IsNullOrWhiteSpace(userTaskNode.Approval.ApproverScope))
                definition.Warnings.Add("审批节点未配置：" + userTaskNode.Code);
        }

        if (definition.Edges.Count < 2)
            definition.Warnings.Add("节点关系不完整，流程无效。");

        var nodeIds = definition.Nodes.Select(n => n.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var edge in definition.Edges)
        {
            if (!nodeIds.Contains(edge.SourceNodeId) || !nodeIds.Contains(edge.TargetNodeId))
            {
                definition.Warnings.Add($"连接线 {edge.Id} 指向不存在的节点（{edge.SourceNodeId} → {edge.TargetNodeId}）。");
            }
        }
    }
}