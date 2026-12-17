namespace Admin.NET.Plugin.WorkFlow;

using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// LogicFlow 导出的图数据。
/// </summary>
public class LogicFlowGraph
{
    [JsonPropertyName("nodes")]
    public List<LogicFlowNode> Nodes { get; set; } = [];

    [JsonPropertyName("edges")]
    public List<LogicFlowEdge> Edges { get; set; } = [];

    [JsonPropertyName("properties")]
    public Dictionary<string, JsonElement>? Properties { get; set; }
}

/// <summary>
/// LogicFlow 节点。
/// </summary>
public class LogicFlowNode
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("x")]
    public double X { get; set; }

    [JsonPropertyName("y")]
    public double Y { get; set; }

    [JsonPropertyName("text")]
    public LogicFlowText? Text { get; set; }

    [JsonPropertyName("properties")]
    public Dictionary<string, JsonElement>? Properties { get; set; }
}

/// <summary>
/// LogicFlow 边。
/// </summary>
public class LogicFlowEdge
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("sourceNodeId")]
    public string SourceNodeId { get; set; } = string.Empty;

    [JsonPropertyName("targetNodeId")]
    public string TargetNodeId { get; set; } = string.Empty;

    [JsonPropertyName("properties")]
    public Dictionary<string, JsonElement>? Properties { get; set; }
}

/// <summary>
/// LogicFlow 文本节点。
/// </summary>
public class LogicFlowText
{
    [JsonPropertyName("value")]
    public string? Value { get; set; }
}

/// <summary>
/// LogicFlow 属性访问器。
/// </summary>
public static class LogicFlowPropertyExtensions
{
    public static string? GetString(this Dictionary<string, JsonElement>? properties, string key)
    {
        if (properties == null || !properties.TryGetValue(key, out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.ToString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => value.ToString()
        };
    }

    public static bool? GetBoolean(this Dictionary<string, JsonElement>? properties, string key)
    {
        if (properties == null || !properties.TryGetValue(key, out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String when bool.TryParse(value.GetString(), out var result) => result,
            _ => null
        };
    }

    public static int? GetInt32(this Dictionary<string, JsonElement>? properties, string key)
    {
        if (properties == null || !properties.TryGetValue(key, out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt32(out var number) => number,
            JsonValueKind.String when int.TryParse(value.GetString(), out var parsed) => parsed,
            _ => null
        };
    }
}