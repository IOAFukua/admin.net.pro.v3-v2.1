namespace Admin.NET.Plugin.WorkFlow;

using System.Text.Json.Serialization;

/// <summary>
/// WorkflowCore DSL 定义。
/// </summary>
public class WorkflowCoreDslDefinition
{
    [JsonPropertyName("workflowCode")]
    public string WorkflowCode { get; set; } = string.Empty;

    [JsonPropertyName("flowCode")]
    public string? FlowCode { get; set; }

    [JsonPropertyName("flowName")]
    public string? FlowName { get; set; }

    [JsonPropertyName("version")]
    public int Version { get; set; }

    [JsonPropertyName("startNodeId")]
    public string? StartNodeId { get; set; }

    [JsonPropertyName("nodes")]
    public List<WorkflowDslNode> Nodes { get; set; } = [];

    [JsonPropertyName("edges")]
    public List<WorkflowDslEdge> Edges { get; set; } = [];

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = [];
}

/// <summary>
/// DSL 节点定义。
/// </summary>
public class WorkflowDslNode
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("type")]
    public WorkflowDslNodeType Type { get; set; } = WorkflowDslNodeType.UserTask;

    [JsonPropertyName("properties")]
    public Dictionary<string, object?> Properties { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("approval")]
    public WorkflowDslApprovalStrategy? Approval { get; set; }
}

/// <summary>
/// DSL 边定义。
/// </summary>
public class WorkflowDslEdge
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("sourceNodeId")]
    public string SourceNodeId { get; set; } = string.Empty;

    [JsonPropertyName("targetNodeId")]
    public string TargetNodeId { get; set; } = string.Empty;

    [JsonPropertyName("conditionExpression")]
    public string? ConditionExpression { get; set; }
}

/// <summary>
/// 审批策略定义。
/// </summary>
public class WorkflowDslApprovalStrategy
{
    [JsonPropertyName("mode")]
    public string? Mode { get; set; }

    [JsonPropertyName("approverType")]
    public string? ApproverType { get; set; }

    [JsonPropertyName("approverScope")]
    public string? ApproverScope { get; set; }

    [JsonPropertyName("autoPass")]
    public bool AutoPass { get; set; }

    [JsonPropertyName("timeoutValue")]
    public int? TimeoutValue { get; set; }

    [JsonPropertyName("timeoutUnit")]
    public string? TimeoutUnit { get; set; }

    [JsonPropertyName("timeoutAction")]
    public string? TimeoutAction { get; set; }

    [JsonPropertyName("rejectStrategy")]
    public string? RejectStrategy { get; set; }
}

/// <summary>
/// DSL 元数据。
/// </summary>
public class WorkflowDslMetadata
{
    public string WorkflowCode { get; set; } = string.Empty;

    public string? FlowCode { get; set; }

    public string? FlowName { get; set; }

    public int Version { get; set; }
}

/// <summary>
/// 转换结果。
/// </summary>
public class LogicFlowConvertResult
{
    public WorkflowCoreDslDefinition Definition { get; set; } = new();

    public string DslJson { get; set; } = string.Empty;
}

/// <summary>
/// DSL 节点类型。
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WorkflowDslNodeType
{
    Start,
    End,
    UserTask,
    ServiceTask,
    SqlTask,
    Gateway,
    Unknown
}