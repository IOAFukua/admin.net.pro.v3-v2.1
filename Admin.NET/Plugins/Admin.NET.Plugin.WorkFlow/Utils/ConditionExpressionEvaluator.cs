// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 条件表达式评估器
/// 用于评估工作流条件网关中的条件表达式
/// </summary>
public static class ConditionExpressionEvaluator
{
    /// <summary>
    /// 评估条件表达式
    /// </summary>
    /// <param name="conditionExpression">条件表达式，如 "tianshu &gt; 3" 或 "tianshu &lt;= 3" 或 "days &gt; 3 &amp;&amp; sex == 1"</param>
    /// <param name="formData">表单数据（JSON格式）</param>
    /// <param name="schemaJson">表单Schema JSON（可选，如果提供则从中动态解析字段映射，否则使用内置映射）</param>
    /// <returns>评估结果，根据配置决定默认行为</returns>
    public static bool Evaluate(string? conditionExpression, string? formData, string? schemaJson = null)
    {
        var options = GetConditionExpressionOptions();
        var logger = GetLogger();

        // 如果条件表达式为空，根据配置决定默认行为
        if (string.IsNullOrWhiteSpace(conditionExpression))
        {
            if (options.EnableDetailedLogging)
            {
                logger?.LogDebug("条件表达式为空，使用默认行为：{DefaultBehavior}", options.DefaultWhenEmpty ? "通过" : "拒绝");
            }
            return options.DefaultWhenEmpty;
        }

        // 解码HTML实体编码（LogicFlow可能存储HTML编码的条件表达式）
        var originalExpression = conditionExpression;
        conditionExpression = WebUtility.HtmlDecode(conditionExpression);

        if (options.EnableDetailedLogging && originalExpression != conditionExpression)
        {
            logger?.LogDebug("条件表达式HTML解码 - 原始: '{Original}', 解码后: '{Decoded}'", originalExpression, conditionExpression);
        }

        // 如果表单数据为空，根据配置决定默认行为
        if (string.IsNullOrWhiteSpace(formData))
        {
            if (options.EnableDetailedLogging)
            {
                logger?.LogWarning("表单数据为空，无法评估条件表达式 '{Expression}'，使用默认行为：{DefaultBehavior}",
                    conditionExpression, options.DefaultWhenFormDataEmpty ? "通过" : "拒绝");
            }
            return options.DefaultWhenFormDataEmpty;
        }

        try
        {
            // 解析表单数据
            JsonDocument? formDataDoc = null;
            try
            {
                formDataDoc = JsonDocument.Parse(formData);
            }
            catch (System.Text.Json.JsonException ex)
            {
                logger?.LogWarning(ex, "解析表单数据 JSON 失败，条件表达式 '{Expression}' 将使用默认行为：{DefaultBehavior}。表单数据：{FormData}",
                    conditionExpression, options.DefaultWhenParseFailed ? "通过" : "拒绝",
                    formData?.Substring(0, Math.Min(200, formData?.Length ?? 0)));
                return options.DefaultWhenParseFailed;
            }

            // 评估条件表达式
            var result = EvaluateExpression(conditionExpression, formDataDoc, options, logger, schemaJson);

            if (options.EnableDetailedLogging)
            {
                logger?.LogDebug("条件表达式评估结果 - 表达式：'{Expression}'，结果：{Result}", conditionExpression, result);
            }

            return result;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "评估条件表达式失败：'{Expression}'，使用默认行为：{DefaultBehavior}",
                conditionExpression, options.DefaultWhenParseFailed ? "通过" : "拒绝");
            return options.DefaultWhenParseFailed;
        }
    }

    /// <summary>
    /// 获取条件表达式配置选项
    /// </summary>
    private static ConditionExpressionOptions GetConditionExpressionOptions()
    {
        try
        {
            var options = App.GetOptions<WorkFlowOptions>();
            return options?.ConditionExpression ?? new ConditionExpressionOptions();
        }
        catch
        {
            return new ConditionExpressionOptions();
        }
    }

    /// <summary>
    /// 获取日志记录器
    /// </summary>
    private static ILogger? GetLogger()
    {
        try
        {
            var loggerFactory = App.GetService<ILoggerFactory>();
            return loggerFactory?.CreateLogger("ConditionExpressionEvaluator");
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 从工作流数据中获取表单数据并评估条件表达式
    /// </summary>
    /// <param name="conditionExpression">条件表达式</param>
    /// <param name="workflowData">工作流数据</param>
    /// <returns>评估结果</returns>
    public static bool EvaluateFromWorkflowData(string? conditionExpression, object? workflowData)
    {
        if (workflowData == null)
        {
            return Evaluate(conditionExpression, null);
        }

        string? formData = null;

        // 从 Dictionary<string, object> 中获取 FormData
        if (workflowData is Dictionary<string, object> dictData)
        {
            if (dictData.TryGetValue("FormData", out var formDataObj))
            {
                formData = formDataObj?.ToString();
            }
        }
        // 从 WorkflowData 中获取 FormData
        else if (workflowData is WorkflowData workflowDataObj)
        {
            if (workflowDataObj.Variables.TryGetValue("FormData", out var formDataVar))
            {
                formData = formDataVar?.ToString();
            }
        }

        return Evaluate(conditionExpression, formData);
    }

    /// <summary>
    /// 评估条件表达式
    /// 支持的操作符：&gt;, &lt;, &gt;=, &lt;=, ==, !=
    /// 支持多条件组合：&amp;&amp; (AND), || (OR)
    /// 示例：days &gt; 3 &amp;&amp; sex == 1, days &gt; 3 || sex == 1
    /// </summary>
    private static bool EvaluateExpression(string expression, JsonDocument formData, ConditionExpressionOptions? options = null, ILogger? logger = null, string? schemaJson = null)
    {
        // 去除空格
        expression = expression.Trim();
        expression = StripOuterParentheses(expression);

        // 先检查是否有逻辑运算符（&& 或 ||）
        var andIndex = FindLogicalOperator(expression, "&&");
        var orIndex = FindLogicalOperator(expression, "||");

        // 如果找到 || 运算符，优先处理（因为 || 的优先级低于 &&）
        if (orIndex >= 0)
        {
            var leftExpr = expression.Substring(0, orIndex).Trim();
            var rightExpr = expression.Substring(orIndex + 2).Trim();
            var leftResult = EvaluateExpression(leftExpr, formData, options, logger, schemaJson);
            var rightResult = EvaluateExpression(rightExpr, formData, options, logger, schemaJson);
            return leftResult || rightResult;
        }

        // 如果找到 && 运算符
        if (andIndex >= 0)
        {
            var leftExpr = expression.Substring(0, andIndex).Trim();
            var rightExpr = expression.Substring(andIndex + 2).Trim();
            var leftResult = EvaluateExpression(leftExpr, formData, options, logger, schemaJson);
            var rightResult = EvaluateExpression(rightExpr, formData, options, logger, schemaJson);
            return leftResult && rightResult;
        }

        // 没有逻辑运算符，评估单个条件
        return EvaluateSingleCondition(expression, formData, options, logger, schemaJson);
    }

    private static string StripOuterParentheses(string expression)
    {
        while (expression.Length >= 2 && expression[0] == '(' && expression[^1] == ')' && IsWholeExpressionWrapped(expression))
        {
            expression = expression[1..^1].Trim();
        }

        return expression;
    }

    private static bool IsWholeExpressionWrapped(string expression)
    {
        var depth = 0;
        var inString = false;
        var stringChar = '\0';

        for (var i = 0; i < expression.Length; i++)
        {
            var ch = expression[i];
            if ((ch == '"' || ch == '\'') && (i == 0 || expression[i - 1] != '\\'))
            {
                if (!inString)
                {
                    inString = true;
                    stringChar = ch;
                }
                else if (ch == stringChar)
                {
                    inString = false;
                    stringChar = '\0';
                }
                continue;
            }

            if (inString)
                continue;

            if (ch == '(')
                depth++;
            else if (ch == ')')
                depth--;

            if (depth == 0 && i < expression.Length - 1)
                return false;
        }

        return depth == 0 && !inString;
    }

    /// <summary>
    /// 查找逻辑运算符的位置（考虑括号和引号）
    /// </summary>
    private static int FindLogicalOperator(string expression, string op)
    {
        var opLength = op.Length;
        var depth = 0; // 括号深度
        var inString = false; // 是否在字符串中
        var stringChar = '\0'; // 字符串引号字符

        for (int i = 0; i <= expression.Length - opLength; i++)
        {
            var ch = expression[i];

            // 处理字符串引号
            if ((ch == '"' || ch == '\'') && (i == 0 || expression[i - 1] != '\\'))
            {
                if (!inString)
                {
                    inString = true;
                    stringChar = ch;
                }
                else if (ch == stringChar)
                {
                    inString = false;
                    stringChar = '\0';
                }
                continue;
            }

            // 如果不在字符串中，处理括号
            if (!inString)
            {
                if (ch == '(')
                    depth++;
                else if (ch == ')')
                    depth--;
            }

            // 如果括号深度为0且不在字符串中，检查是否匹配逻辑运算符
            if (depth == 0 && !inString)
            {
                if (i + opLength <= expression.Length)
                {
                    var substr = expression.Substring(i, opLength);
                    if (substr == op)
                    {
                        // 确保前后不是另一个逻辑运算符的一部分（如 &&&）
                        var beforeOk = i == 0 || !char.IsLetterOrDigit(expression[i - 1]);
                        var afterOk = i + opLength >= expression.Length || !char.IsLetterOrDigit(expression[i + opLength]);
                        if (beforeOk && afterOk)
                        {
                            return i;
                        }
                    }
                }
            }
        }

        return -1;
    }

    /// <summary>
    /// 评估单个条件表达式
    /// </summary>
    private static bool EvaluateSingleCondition(string expression, JsonDocument formData, ConditionExpressionOptions? options = null, ILogger? logger = null, string? schemaJson = null)
    {
        // 去除空格
        expression = expression.Trim();

        // 支持的比较操作符
        var operators = new[] { ">=", "<=", "!=", "==", ">", "<" };

        string? op = null;
        int opIndex = -1;

        // 查找操作符（需要处理字符串中的操作符）
        foreach (var opItem in operators)
        {
            opIndex = FindComparisonOperator(expression, opItem);
            if (opIndex > 0)
            {
                op = opItem;
                break;
            }
        }

        if (op == null || opIndex <= 0)
        {
            logger?.LogWarning("无法解析条件表达式 '{Expression}'，找不到有效的比较操作符", expression);
            // 无法解析，根据配置决定默认行为
            var defaultBehavior = options?.DefaultWhenParseFailed ?? false;
            return defaultBehavior;
        }

        // 提取左侧（字段名）和右侧（值）
        var leftPart = expression.Substring(0, opIndex).Trim();
        var rightPart = expression.Substring(opIndex + op.Length).Trim();

        // 从表单数据中获取字段值
        var fieldValue = GetFieldValue(formData, leftPart, options, logger, schemaJson);
        if (fieldValue == null)
        {
            // 字段不存在时的处理逻辑
            // 对于比较运算符（>、<、>=、<=），字段不存在应该返回false（拒绝），避免互斥条件中选择错误分支
            // 对于相等运算符（==、!=），可以使用配置的默认行为
            if (op is ">" or "<" or ">=" or "<=")
            {
                logger?.LogWarning("条件表达式中使用的字段 '{FieldName}' 在表单数据中不存在，比较运算符 '{Operator}' 返回false（拒绝分支）",
                    leftPart, op);
                return false;
            }
            else
            {
                // 对于 == 和 != 操作符，使用配置的默认行为
                var defaultBehavior = options?.DefaultWhenFieldNotFound ?? true;
                logger?.LogWarning("条件表达式中使用的字段 '{FieldName}' 在表单数据中不存在，使用默认行为：{DefaultBehavior}",
                    leftPart, defaultBehavior ? "通过" : "拒绝");
                return defaultBehavior;
            }
        }

        // 解析右侧值
        var rightValue = ParseValue(rightPart);

        // 记录详细的比较信息
        logger?.LogInformation("条件表达式比较 - 字段名: '{FieldName}', 字段值: {FieldValue} ({FieldValueType}), 操作符: '{Operator}', 比较值: {RightValue} ({RightValueType})",
            leftPart, fieldValue, fieldValue?.GetType().Name, op, rightValue, rightValue?.GetType().Name);

        // 执行比较
        var result = CompareValues(fieldValue, op, rightValue);

        logger?.LogInformation("条件表达式比较结果 - 表达式: '{Expression}', 结果: {Result}",
            expression, result);

        return result;
    }

    /// <summary>
    /// 查找比较运算符的位置（考虑字符串）
    /// </summary>
    private static int FindComparisonOperator(string expression, string op)
    {
        var inString = false;
        var stringChar = '\0';

        for (int i = 0; i <= expression.Length - op.Length; i++)
        {
            var ch = expression[i];

            // 处理字符串引号
            if ((ch == '"' || ch == '\'') && (i == 0 || expression[i - 1] != '\\'))
            {
                if (!inString)
                {
                    inString = true;
                    stringChar = ch;
                }
                else if (ch == stringChar)
                {
                    inString = false;
                    stringChar = '\0';
                }
                continue;
            }

            // 如果不在字符串中，检查是否匹配操作符
            if (!inString)
            {
                if (i + op.Length <= expression.Length)
                {
                    var substr = expression.Substring(i, op.Length);
                    if (substr == op)
                    {
                        return i;
                    }
                }
            }
        }

        return -1;
    }

    /// <summary>
    /// 从表单数据中获取字段值
    /// 支持字段名映射：如果找不到指定字段名，会尝试查找常见的中文字段名
    /// 支持大小写不敏感查找：如果找不到精确匹配，会尝试大小写不敏感查找
    /// 支持 VForm3 表单数据格式：字段可能在不同层级
    /// </summary>
    private static object? GetFieldValue(JsonDocument formData, string fieldName, ConditionExpressionOptions? options = null, ILogger? logger = null, string? schemaJson = null)
    {
        try
        {
            // 记录所有可用的字段名（用于调试）
            if (options?.EnableDetailedLogging == true)
            {
                var availableFields = string.Join(", ", formData.RootElement.EnumerateObject().Select(p => $"'{p.Name}'"));
                logger?.LogDebug("查找字段值 - 字段名: '{FieldName}', 可用字段: [{AvailableFields}]", fieldName, availableFields);
            }

            // 尝试从根对象获取字段（精确匹配）
            if (formData.RootElement.TryGetProperty(fieldName, out var property))
            {
                var value = GetJsonValue(property);
                if (options?.EnableDetailedLogging == true)
                {
                    logger?.LogDebug("找到字段值（精确匹配）- 字段名: '{FieldName}', 值: {Value} ({ValueType})",
                        fieldName, value, value?.GetType().Name);
                }
                return value;
            }

            // 如果字段名包含点号，尝试嵌套访问（如 "user.name"）
            if (fieldName.Contains('.'))
            {
                var parts = fieldName.Split('.');
                JsonElement current = formData.RootElement;

                foreach (var part in parts)
                {
                    if (current.TryGetProperty(part, out var next))
                    {
                        current = next;
                    }
                    else
                    {
                        // 尝试大小写不敏感查找
                        var found = false;
                        foreach (var prop in current.EnumerateObject())
                        {
                            if (string.Equals(prop.Name, part, StringComparison.OrdinalIgnoreCase))
                            {
                                current = prop.Value;
                                found = true;
                                break;
                            }
                        }
                        if (!found)
                        {
                            return null;
                        }
                    }
                }

                return GetJsonValue(current);
            }

            // 如果找不到字段，尝试大小写不敏感查找（用于处理业务模块表单字段名大小写不一致的问题）
            foreach (var prop in formData.RootElement.EnumerateObject())
            {
                if (string.Equals(prop.Name, fieldName, StringComparison.OrdinalIgnoreCase))
                {
                    return GetJsonValue(prop.Value);
                }
            }

            // 如果找不到字段，尝试查找常见的中文字段名映射（优先从Schema中解析，否则使用内置映射）
            var chineseFieldName = GetChineseFieldName(fieldName, schemaJson);
            if (chineseFieldName != null && formData.RootElement.TryGetProperty(chineseFieldName, out var chineseProperty))
            {
                if (options?.EnableDetailedLogging == true)
                {
                    logger?.LogDebug("找到字段值（中文字段名映射）- 字段名: '{FieldName}' -> '{ChineseFieldName}', 值: {Value}",
                        fieldName, chineseFieldName, GetJsonValue(chineseProperty));
                }
                return GetJsonValue(chineseProperty);
            }

            // 字段未找到，记录警告日志（即使未启用详细日志，也要记录字段未找到的情况）
            var allAvailableFields = string.Join(", ", formData.RootElement.EnumerateObject().Select(p => $"'{p.Name}'"));
            var formDataPreview = formData.RootElement.ToString().Substring(0, Math.Min(300, formData.RootElement.ToString().Length));
            logger?.LogWarning("字段未找到 - 查找的字段名: '{FieldName}', 可用字段: [{AvailableFields}], 表单数据预览: {FormDataPreview}, 已尝试：精确匹配、大小写不敏感、中文字段名映射",
                fieldName, allAvailableFields, formDataPreview);

            return null;
        }
        catch (Exception ex)
        {
            try
            {
                var loggerFactory = App.GetService<ILoggerFactory>();
                var innerLogger = loggerFactory?.CreateLogger("ConditionExpressionEvaluator");
                innerLogger?.LogWarning(ex, "获取 JSON 属性值失败，属性名：{PropertyName}", fieldName ?? "unknown");
            }
            catch { }
            return null;
        }
    }

    /// <summary>
    /// 获取字段名映射（从表单Schema动态解析或使用内置映射）
    /// </summary>
    /// <param name="englishFieldName">英文字段名</param>
    /// <param name="schemaJson">表单Schema JSON（可选，如果提供则从中解析字段映射）</param>
    private static string? GetChineseFieldName(string englishFieldName, string? schemaJson = null)
    {
        // 优先从Schema中解析字段映射（如果提供了Schema）
        if (!string.IsNullOrWhiteSpace(schemaJson))
        {
            try
            {
                var schemaDoc = JsonDocument.Parse(schemaJson);
                var fieldMapping = ExtractFieldMappingFromSchema(schemaDoc);

                // 尝试从Schema映射中查找
                if (fieldMapping.TryGetValue(englishFieldName, out var chineseName))
                {
                    return chineseName;
                }
            }
            catch (System.Text.Json.JsonException)
            {
                // Schema解析失败，回退到内置映射
            }
        }

        // 回退到内置的常见字段名映射（向后兼容）
        return GetBuiltInFieldNameMapping(englishFieldName);
    }

    /// <summary>
    /// 从VForm3 Schema中提取字段名映射（fieldName -> label）
    /// </summary>
    /// <param name="schemaDoc">Schema JSON文档</param>
    /// <returns>字段名映射字典（英文名 -> 中文名）</returns>
    private static Dictionary<string, string> ExtractFieldMappingFromSchema(JsonDocument schemaDoc)
    {
        var mapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // VForm3 Schema结构通常包含 widgetList，每个widget有 fieldName 和 label
            // 结构示例: { "widgetList": [{ "fieldName": "Days", "label": "天数", ... }, ...] }
            if (schemaDoc.RootElement.TryGetProperty("widgetList", out var widgetList))
            {
                foreach (var widget in widgetList.EnumerateArray())
                {
                    if (widget.TryGetProperty("fieldName", out var fieldNameProp) &&
                        widget.TryGetProperty("label", out var labelProp))
                    {
                        var fieldName = fieldNameProp.GetString();
                        var label = labelProp.GetString();

                        if (!string.IsNullOrWhiteSpace(fieldName) && !string.IsNullOrWhiteSpace(label))
                        {
                            // 支持大小写不敏感的查找
                            if (!mapping.ContainsKey(fieldName))
                            {
                                mapping[fieldName] = label;
                            }
                        }
                    }
                }
            }

            // 也尝试从 schema 的 formRules 或其他可能的字段定义位置提取
            // 根据实际VForm3 Schema结构调整
        }
        catch (Exception)
        {
            // 解析失败，返回空映射，将使用内置映射
        }

        return mapping;
    }

    /// <summary>
    /// 获取内置的常见字段名映射（向后兼容）
    /// </summary>
    private static string? GetBuiltInFieldNameMapping(string englishFieldName)
    {
        // 常见字段名映射（作为兜底方案）
        var fieldNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "tianshu", "天数" },
            { "days", "天数" },
            { "Days", "天数" },
            { "sex", "性别" },
            { "gender", "性别" },
            { "name", "姓名" },
            { "Name", "姓名" },
            { "age", "年龄" },
            { "amount", "金额" },
            { "money", "金额" },
            { "reason", "原因" },
            { "Resion", "请假事由" }, // 支持拼写错误的字段名
            { "description", "描述" },
            { "remark", "备注" },
            { "remarks", "备注" }
        };

        return fieldNameMap.TryGetValue(englishFieldName, out var chineseName) ? chineseName : null;
    }

    /// <summary>
    /// 获取JSON元素的值
    /// </summary>
    private static object? GetJsonValue(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.TryGetInt64(out var longVal) ? longVal : (object?)element.GetDecimal(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => element.ToString()
        };
    }

    /// <summary>
    /// 解析值（支持数字、字符串、布尔值）
    /// </summary>
    private static object? ParseValue(string value)
    {
        value = value.Trim();

        // 去除引号（字符串）
        if ((value.StartsWith('"') && value.EndsWith('"')) ||
            (value.StartsWith('\'') && value.EndsWith('\'')))
        {
            return value.Substring(1, value.Length - 2);
        }

        // 布尔值
        if (value.Equals("true", StringComparison.OrdinalIgnoreCase))
            return true;
        if (value.Equals("false", StringComparison.OrdinalIgnoreCase))
            return false;

        // 数字
        if (long.TryParse(value, out var longVal))
            return longVal;
        if (decimal.TryParse(value, out var decimalVal))
            return decimalVal;

        // 默认返回字符串
        return value;
    }

    /// <summary>
    /// 比较两个值
    /// </summary>
    private static bool CompareValues(object? left, string op, object? right)
    {
        // 如果任一值为null，只支持 == 和 !=
        if (left == null || right == null)
        {
            return op switch
            {
                "==" => left == null && right == null,
                "!=" => left != null || right != null,
                _ => false
            };
        }

        // 尝试转换为数字进行比较
        if (TryConvertToNumber(left, out var leftNum) && TryConvertToNumber(right, out var rightNum))
        {
            return op switch
            {
                ">" => leftNum > rightNum,
                "<" => leftNum < rightNum,
                ">=" => leftNum >= rightNum,
                "<=" => leftNum <= rightNum,
                "==" => Math.Abs(leftNum - rightNum) < 0.0001m, // 浮点数比较
                "!=" => Math.Abs(leftNum - rightNum) >= 0.0001m,
                _ => false
            };
        }

        // 字符串比较
        var leftStr = left.ToString() ?? string.Empty;
        var rightStr = right.ToString() ?? string.Empty;

        // 对于字符串比较，使用当前文化设置（支持中文字符）
        return op switch
        {
            "==" => leftStr.Equals(rightStr, StringComparison.CurrentCulture),
            "!=" => !leftStr.Equals(rightStr, StringComparison.CurrentCulture),
            _ => false
        };
    }

    /// <summary>
    /// 尝试将值转换为数字
    /// </summary>
    private static bool TryConvertToNumber(object? value, out decimal number)
    {
        number = 0;

        if (value == null)
            return false;

        if (value is decimal d)
        {
            number = d;
            return true;
        }

        if (value is long l)
        {
            number = l;
            return true;
        }

        if (value is int i)
        {
            number = i;
            return true;
        }

        if (value is double db)
        {
            number = (decimal)db;
            return true;
        }

        if (value is float f)
        {
            number = (decimal)f;
            return true;
        }

        // 尝试将字符串转换为数字（包括处理前导/尾随空格）
        if (value is string str)
        {
            // 去除前后空格
            str = str.Trim();
            if (decimal.TryParse(str, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                number = parsed;
                return true;
            }
        }

        // 最后尝试通过 ToString() 转换
        if (decimal.TryParse(value.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var finalParsed))
        {
            number = finalParsed;
            return true;
        }

        return false;
    }
}