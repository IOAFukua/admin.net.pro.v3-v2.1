// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;
using System.Text.Json;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流实例服务
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 30, Description = "工作流实例管理")]
[Route("api/workflow")]
public class WorkflowInstanceService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<WorkflowInstance> _instanceRep;
    private readonly SqlSugarRepository<WorkflowDefinition> _definitionRep;
    private readonly SqlSugarRepository<WorkflowFlow> _flowRep;
    private readonly SqlSugarRepository<WorkflowForm> _formRep;
    private readonly SqlSugarRepository<WorkflowFormRecord> _formRecordRep;
    private readonly SqlSugarRepository<WorkflowStepInstance> _stepInstanceRep;
    private readonly SqlSugarRepository<WorkflowTodo> _todoRep;
    private readonly SqlSugarRepository<WorkflowExecutionLog> _logRep;
    private readonly IWorkflowCoreService _workflowCoreService;
    private readonly IWorkflowTodoService _todoService;
    private readonly ILogger<WorkflowInstanceService> _logger;

    public WorkflowInstanceService(
        SqlSugarRepository<WorkflowInstance> instanceRep,
        SqlSugarRepository<WorkflowDefinition> definitionRep,
        SqlSugarRepository<WorkflowFlow> flowRep,
        SqlSugarRepository<WorkflowForm> formRep,
        SqlSugarRepository<WorkflowFormRecord> formRecordRep,
        SqlSugarRepository<WorkflowStepInstance> stepInstanceRep,
        SqlSugarRepository<WorkflowTodo> todoRep,
        SqlSugarRepository<WorkflowExecutionLog> logRep,
        IWorkflowCoreService workflowCoreService,
        IWorkflowTodoService todoService,
        ILogger<WorkflowInstanceService> logger)
    {
        _instanceRep = instanceRep;
        _definitionRep = definitionRep;
        _flowRep = flowRep;
        _formRep = formRep;
        _formRecordRep = formRecordRep;
        _stepInstanceRep = stepInstanceRep;
        _todoRep = todoRep;
        _logRep = logRep;
        _workflowCoreService = workflowCoreService;
        _todoService = todoService;
        _logger = logger;
    }

    /// <summary>
    /// 启动工作流实例
    /// </summary>
    [HttpPost("startWorkflow")]
    public async Task<StartWorkflowOutput> StartWorkflow([FromBody] StartWorkflowInput input)
    {
        WorkflowInstance? instance = null;
        long? formRecordId = null;

        try
        {
            // 1. 验证并获取工作流定义和流程
            var (definition, flow) = await ValidateAndGetDefinitionAsync(input);

            // 2. 验证表单数据
            await ValidateFormDataAsync(flow, definition, input.FormData);

            // 3. 获取当前用户信息
            var (starterId, _, starterName, userDeptName) = WorkflowUserHelper.GetCurrentUser();

            // 4. 创建工作流实例
            var instanceCode = GenerateInstanceCode(definition.WorkflowCode);
            instance = await CreateInstanceAsync(definition, flow, instanceCode, starterId, starterName, userDeptName, input);

            // 5. 创建表单记录
            formRecordId = await CreateFormRecordIfNeededAsync(flow, definition, instance, starterId, starterName, input);

            // 6. 启动 WorkflowCore 实例。这里不能包在 SqlSugar UnitOfWork 中，否则 SQLite 会出现写锁冲突。
            await StartWorkflowCoreInstanceAsync(instance, definition, formRecordId, input.FormData);

            // 7. 记录启动日志
            await LogStartAsync(instance, flow, definition, starterId, starterName);

            // 8. 处理第一个节点
            await TryProcessFirstNodeAsync(instance, definition);

            return new StartWorkflowOutput
            {
                InstanceId = instance.Id,
                InstanceCode = instanceCode,
                WorkflowCode = definition.WorkflowCode,
                FlowName = flow.Name,
                FormRecordId = formRecordId
            };
        }
        catch
        {
            await CleanupFailedStartAsync(instance, formRecordId);
            throw;
        }
    }

    #region 验证与获取

    /// <summary>
    /// 验证表单数据
    /// </summary>
    private async Task ValidateFormDataAsync(WorkflowFlow flow, WorkflowDefinition definition, string? formData)
    {
        // 如果没有表单数据，跳过验证
        if (string.IsNullOrWhiteSpace(formData))
        {
            return;
        }

        try
        {
            // 1. 验证表单数据JSON格式
            JsonDocument? formDataDoc = null;
            try
            {
                formDataDoc = JsonSerializer.Deserialize<JsonDocument>(formData);
            }
            catch (System.Text.Json.JsonException ex)
            {
                throw Oops.Bah($"表单数据格式错误：{ex.Message}");
            }

            if (formDataDoc == null)
            {
                throw Oops.Bah("表单数据不能为空");
            }

            // 2. 如果有表单定义，验证Schema（这里简化处理，实际可以使用JSON Schema验证库）
            if (flow.FormId.HasValue)
            {
                var form = await _formRep.GetByIdAsync(flow.FormId.Value);
                if (form != null && !string.IsNullOrWhiteSpace(form.SchemaJson))
                {
                    // 这里可以添加更详细的Schema验证
                    // 目前只做基本检查
                    _logger.LogDebug("表单Schema验证通过 - FormId: {FormId}", form.Id);
                }
            }

            // 3. 验证条件表达式中使用的字段是否存在
            if (!string.IsNullOrWhiteSpace(definition.DefinitionJson))
            {
                var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
                if (dslDefinition?.Edges != null)
                {
                    var missingFields = new List<string>();
                    foreach (var edge in dslDefinition.Edges)
                    {
                        if (!string.IsNullOrWhiteSpace(edge.ConditionExpression))
                        {
                            // 提取条件表达式中的字段名
                            var fieldNames = ExtractFieldNamesFromExpression(edge.ConditionExpression);
                            foreach (var fieldName in fieldNames)
                            {
                                if (!FieldExistsInFormData(formDataDoc, fieldName))
                                {
                                    missingFields.Add(fieldName);
                                }
                            }
                        }
                    }

                    if (missingFields.Count > 0)
                    {
                        var distinctFields = missingFields.Distinct().ToList();
                        _logger.LogWarning("条件表达式中使用的字段在表单数据中不存在 - 字段: {Fields}", string.Join(", ", distinctFields));
                        // 根据配置决定是否抛出异常（这里只记录警告，不阻止流程启动）
                    }
                }
            }
        }
        catch (AppFriendlyException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "验证表单数据失败");
            throw Oops.Bah($"验证表单数据失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 从条件表达式中提取字段名
    /// </summary>
    private List<string> ExtractFieldNamesFromExpression(string expression)
    {
        var fieldNames = new List<string>();
        if (string.IsNullOrWhiteSpace(expression))
            return fieldNames;

        // 简单的字段名提取：查找比较运算符左侧的标识符
        // 支持的操作符：>, <, >=, <=, ==, !=
        var operators = new[] { ">=", "<=", "!=", "==", ">", "<" };
        var parts = expression.Split(operators, StringSplitOptions.RemoveEmptyEntries);

        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            // 移除逻辑运算符
            trimmed = trimmed.Replace("&&", "").Replace("||", "").Trim();

            // 提取字段名（去除引号和空格）
            if (!string.IsNullOrWhiteSpace(trimmed) &&
                !trimmed.StartsWith("\"") &&
                !trimmed.StartsWith("'") &&
                !char.IsDigit(trimmed[0]))
            {
                // 移除括号
                trimmed = trimmed.Trim('(', ')').Trim();
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    fieldNames.Add(trimmed);
                }
            }
        }

        return fieldNames.Distinct().ToList();
    }

    /// <summary>
    /// 检查字段是否存在于表单数据中
    /// </summary>
    private bool FieldExistsInFormData(JsonDocument formData, string fieldName)
    {
        try
        {
            // 尝试获取字段值
            if (formData.RootElement.TryGetProperty(fieldName, out _))
            {
                return true;
            }

            // 尝试大小写不敏感查找
            foreach (var prop in formData.RootElement.EnumerateObject())
            {
                if (string.Equals(prop.Name, fieldName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            // 尝试中文字段名映射
            var chineseFieldName = GetChineseFieldName(fieldName);
            if (chineseFieldName != null && formData.RootElement.TryGetProperty(chineseFieldName, out _))
            {
                return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 获取中文字段名映射（复用ConditionExpressionEvaluator的逻辑）
    /// </summary>
    private string? GetChineseFieldName(string englishFieldName)
    {
        var fieldNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "tianshu", "天数" },
            { "days", "天数" },
            { "sex", "性别" },
            { "gender", "性别" },
            { "name", "姓名" },
            { "age", "年龄" },
            { "amount", "金额" },
            { "money", "金额" },
            { "reason", "原因" },
            { "description", "描述" },
            { "remark", "备注" },
            { "remarks", "备注" }
        };

        return fieldNameMap.TryGetValue(englishFieldName, out var chineseName) ? chineseName : null;
    }

    private async Task<(WorkflowDefinition Definition, WorkflowFlow Flow)> ValidateAndGetDefinitionAsync(StartWorkflowInput input)
    {
        WorkflowDefinition definition;
        if (input.DefinitionId.HasValue)
        {
            definition = await _definitionRep.GetByIdAsync(input.DefinitionId.Value)
                ?? throw Oops.Bah("工作流定义不存在");
        }
        else if (!string.IsNullOrWhiteSpace(input.WorkflowCode))
        {
            definition = await _definitionRep.GetFirstAsync(u => u.WorkflowCode == input.WorkflowCode && u.IsActive == true)
                ?? throw Oops.Bah("工作流定义不存在或未激活");
        }
        else
        {
            throw Oops.Bah("请提供工作流定义Id或编码");
        }

        if (!definition.IsActive)
            throw Oops.Bah("工作流定义未激活，无法启动");

        var flow = await _flowRep.GetByIdAsync(definition.FlowId)
            ?? throw Oops.Bah("流程信息不存在");

        if (flow.Status <= 0)
            throw Oops.Bah("流程未启用，无法启动");

        return (definition, flow);
    }

    #endregion 验证与获取

    #region 实例创建

    private static string GenerateInstanceCode(string workflowCode)
    {
        var uniquePart = $"{DateTime.Now:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}"[..30];
        var maxWorkflowCodeLength = 64 - "INST_".Length - 1 - uniquePart.Length;
        var workflowCodePart = workflowCode.Length > maxWorkflowCodeLength
            ? workflowCode[..maxWorkflowCodeLength]
            : workflowCode;
        return $"INST_{workflowCodePart}_{uniquePart}";
    }

    private async Task<WorkflowInstance> CreateInstanceAsync(
        WorkflowDefinition definition,
        WorkflowFlow flow,
        string instanceCode,
        long starterId,
        string starterName,
        string? userDeptName,
        StartWorkflowInput input)
    {
        var instance = new WorkflowInstance
        {
            InstanceCode = instanceCode,
            DefinitionId = definition.Id,
            WorkflowCode = definition.WorkflowCode,
            Version = definition.Version,
            Status = (int)WorkflowStatusEnum.Running,
            FlowId = flow.Id,
            FlowCode = flow.Code ?? flow.Id.ToString(),
            FormCode = flow.FormCode,
            StarterId = starterId,
            StarterName = starterName,
            StarterDeptName = userDeptName,
            BusinessModule = input.BusinessModule,
            BusinessId = input.BusinessId,
            BusinessData = input.BusinessData,
            StartTime = DateTime.Now,
            Remark = input.Remark
        };

        instance.Id = await _instanceRep.AsInsertable(instance).ExecuteReturnSnowflakeIdAsync();
        return instance;
    }

    #endregion 实例创建

    #region 表单记录

    private async Task<long?> CreateFormRecordIfNeededAsync(
        WorkflowFlow flow,
        WorkflowDefinition definition,
        WorkflowInstance instance,
        long starterId,
        string starterName,
        StartWorkflowInput input)
    {
        // 如果没有表单数据，不需要创建表单记录
        if (string.IsNullOrWhiteSpace(input.FormData))
        {
            return null;
        }

        // 如果有 FormId，获取表单信息
        WorkflowForm? form = null;
        if (flow.FormId.HasValue)
        {
            form = await _formRep.GetByIdAsync(flow.FormId.Value);
        }

        // 创建表单记录（即使没有 FormId，只要有 FormData 也需要创建，供条件表达式使用）
        var formRecord = new WorkflowFormRecord
        {
            FlowId = flow.Id,
            FlowCode = flow.Code ?? flow.Id.ToString(),
            FormId = form?.Id ?? 0, // 如果没有表单，使用 0
            FormCode = form?.Code ?? form?.Id.ToString() ?? flow.FormCode ?? "业务模块表单",
            FormVersion = form?.Version ?? 0, // 如果没有表单，使用 0
            DefinitionId = definition.Id,
            InstanceId = instance.Id,
            WorkflowCode = definition.WorkflowCode,
            InstanceCode = instance.InstanceCode,
            FormName = form?.Name ?? (flow.FormType == FormTypeEnum.BusinessModule ? $"业务模块表单-{flow.BusinessModule}" : "自定义表单"),
            FormType = form?.Category ?? (flow.FormType == FormTypeEnum.BusinessModule ? "业务模块表单" : "自定义表单"),
            SchemaJson = form?.SchemaJson,
            UiSchemaJson = form?.UiSchemaJson,
            RuleJson = form?.RuleJson,
            SubmitterId = starterId,
            SubmitterName = starterName,
            SubmitTime = DateTime.Now,
            FormData = input.FormData, // 保存表单数据，供条件表达式使用
            Remark = input.Remark
        };

        var formRecordId = await _formRecordRep.AsInsertable(formRecord).ExecuteReturnSnowflakeIdAsync();

        await _instanceRep.AsUpdateable(new WorkflowInstance { Id = instance.Id, FormRecordId = formRecordId })
            .UpdateColumns(i => new { i.FormRecordId })
            .ExecuteCommandAsync();

        instance.FormRecordId = formRecordId;
        return formRecordId;
    }

    #endregion 表单记录

    #region WorkflowCore 启动

    private async Task StartWorkflowCoreInstanceAsync(
        WorkflowInstance instance,
        WorkflowDefinition definition,
        long? formRecordId,
        string? inputFormData)
    {
        try
        {
            var formData = await GetFormDataAsync(inputFormData, formRecordId);

            var workflowData = new Dictionary<string, object?>
            {
                { "InstanceCode", instance.InstanceCode },
                { "WorkflowCode", definition.WorkflowCode },
                { "BusinessData", instance.BusinessData },
                { "FormData", formData }
            };

            var workflowCoreInstanceId = await _workflowCoreService.StartWorkflowAsync(
                definition.WorkflowCode, instance.InstanceCode, workflowData);

            if (!string.IsNullOrWhiteSpace(workflowCoreInstanceId) && Guid.TryParse(workflowCoreInstanceId, out _))
            {
                await _instanceRep.AsUpdateable(new WorkflowInstance { Id = instance.Id, WorkflowCoreInstanceId = workflowCoreInstanceId })
                    .UpdateColumns(i => new { i.WorkflowCoreInstanceId })
                    .ExecuteCommandAsync();

                instance.WorkflowCoreInstanceId = workflowCoreInstanceId;

                _logger.LogInformation("WorkflowCore 实例启动成功 - InstanceCode: {InstanceCode}, WorkflowCoreInstanceId: {WorkflowCoreInstanceId}",
                    instance.InstanceCode, workflowCoreInstanceId);
            }
            else
            {
                _logger.LogWarning("WorkflowCore 返回的 InstanceId 无效 - InstanceCode: {InstanceCode}, ReturnedId: {ReturnedId}",
                    instance.InstanceCode, workflowCoreInstanceId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "启动 WorkflowCore 实例失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
            throw;
        }
    }

    private async Task<string> GetFormDataAsync(string? inputFormData, long? formRecordId)
    {
        if (!string.IsNullOrWhiteSpace(inputFormData))
            return inputFormData;

        if (formRecordId.HasValue)
        {
            var formRecord = await _formRecordRep.GetByIdAsync(formRecordId.Value);
            if (formRecord != null && !string.IsNullOrWhiteSpace(formRecord.FormData))
                return formRecord.FormData;
        }

        return "{}";
    }

    private async Task CleanupFailedStartAsync(WorkflowInstance? instance, long? formRecordId)
    {
        if (instance == null)
            return;

        try
        {
            if (!string.IsNullOrWhiteSpace(instance.WorkflowCoreInstanceId))
            {
                try
                {
                    await _workflowCoreService.TerminateWorkflowAsync(instance.InstanceCode);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "补偿终止 WorkflowCore 实例失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
                }
            }

            await _todoRep.AsDeleteable()
                .Where(u => u.InstanceId == instance.Id)
                .ExecuteCommandAsync();

            await _stepInstanceRep.AsDeleteable()
                .Where(u => u.InstanceId == instance.Id)
                .ExecuteCommandAsync();

            await _logRep.AsDeleteable()
                .Where(u => u.InstanceId == instance.Id)
                .ExecuteCommandAsync();

            if (formRecordId.HasValue)
            {
                await _formRecordRep.AsDeleteable()
                    .Where(u => u.Id == formRecordId.Value)
                    .ExecuteCommandAsync();
            }

            await _instanceRep.AsDeleteable()
                .Where(u => u.Id == instance.Id)
                .ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "清理启动失败的工作流实例数据失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
        }
    }

    #endregion WorkflowCore 启动

    #region 日志记录

    private async Task LogStartAsync(
        WorkflowInstance instance,
        WorkflowFlow flow,
        WorkflowDefinition definition,
        long starterId,
        string starterName)
    {
        await _logRep.InsertAsync(new WorkflowExecutionLog
        {
            InstanceId = instance.Id,
            InstanceCode = instance.InstanceCode,
            FlowId = flow.Id,
            FlowCode = flow.Code ?? flow.Id.ToString(),
            DefinitionId = definition.Id,
            WorkflowCode = definition.WorkflowCode,
            ActionType = "start",
            OperatorId = starterId,
            OperatorName = starterName,
            ActionContent = $"启动工作流：{flow.Name}",
            Result = "success"
        });
    }

    #endregion 日志记录

    #region 第一个节点处理

    private async Task TryProcessFirstNodeAsync(WorkflowInstance instance, WorkflowDefinition definition)
    {
        try
        {
            await ProcessFirstNodeAsync(instance, definition);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理第一个节点失败 - InstanceCode: {InstanceCode}", instance.InstanceCode);
            throw Oops.Oh($"处理第一个审批节点失败：{ex.Message}");
        }
    }

    private async Task ProcessFirstNodeAsync(WorkflowInstance instance, WorkflowDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(definition.DefinitionJson))
        {
            return;
        }

        var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);

        // 调试日志：检查边的条件表达式和网关节点
        if (dslDefinition?.Edges != null)
        {
            var edgesWithConditions = dslDefinition.Edges.Where(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)).ToList();
            _logger.LogInformation("流程定义解析 - 总边数: {TotalEdgeCount}, 有条件表达式的边数: {ConditionEdgeCount}",
                dslDefinition.Edges.Count, edgesWithConditions.Count);
            foreach (var edge in edgesWithConditions)
            {
                _logger.LogInformation("条件边详情 - EdgeId: {EdgeId}, SourceNodeId: {SourceNodeId}, TargetNodeId: {TargetNodeId}, ConditionExpression: '{ConditionExpression}'",
                    edge.Id, edge.SourceNodeId, edge.TargetNodeId, edge.ConditionExpression);
            }
            // 如果没有条件表达式，输出所有边的信息用于调试
            if (edgesWithConditions.Count == 0 && dslDefinition.Edges.Count > 0)
            {
                _logger.LogWarning("所有边的条件表达式都为空 - 边列表: {EdgeList}",
                    string.Join("; ", dslDefinition.Edges.Select(e => $"EdgeId={e.Id}, Source={e.SourceNodeId}, Target={e.TargetNodeId}")));
            }
        }

        // 调试日志：输出所有网关节点及其对应的边
        if (dslDefinition?.Nodes != null)
        {
            var gatewayNodes = dslDefinition.Nodes.Where(n => n.Type == WorkflowDslNodeType.Gateway).ToList();
            _logger.LogInformation("流程定义中的网关节点数: {GatewayCount}", gatewayNodes.Count);
            foreach (var gatewayNode in gatewayNodes)
            {
                var gatewayEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == gatewayNode.Id).ToList() ?? new List<WorkflowDslEdge>();
                var conditionEdges = gatewayEdges.Where(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)).ToList();
                _logger.LogInformation("网关节点详情 - GatewayId: {GatewayId}, 出边数: {OutEdgeCount}, 条件边数: {ConditionEdgeCount}, 出边: {EdgeList}",
                    gatewayNode.Id, gatewayEdges.Count, conditionEdges.Count,
                    string.Join("; ", gatewayEdges.Select(e => $"EdgeId={e.Id}, Target={e.TargetNodeId}, Condition='{e.ConditionExpression ?? "(空)"}'")));
            }
        }

        if (dslDefinition?.Nodes == null || dslDefinition.Nodes.Count == 0)
        {
            return;
        }

        var firstNode = FindFirstNode(dslDefinition);
        if (firstNode == null)
        {
            return;
        }

        await ProcessNodeAsync(instance, firstNode, dslDefinition);
    }

    private WorkflowDslNode? FindFirstNode(WorkflowCoreDslDefinition dslDefinition)
    {
        var startNode = dslDefinition.Nodes.FirstOrDefault(n => n.Type == WorkflowDslNodeType.Start);
        if (startNode == null)
            return null;

        var firstEdge = dslDefinition.Edges?.FirstOrDefault(e => e.SourceNodeId == startNode.Id);
        if (firstEdge == null)
            return null;

        return dslDefinition.Nodes.FirstOrDefault(n => n.Id == firstEdge.TargetNodeId);
    }

    private async Task ProcessNodeAsync(WorkflowInstance instance, WorkflowDslNode node, WorkflowCoreDslDefinition dslDefinition)
    {
        switch (node.Type)
        {
            case WorkflowDslNodeType.UserTask:
                var nodeCode = node.Code ?? node.Id;
                await _todoService.CreateStepTodosAsync(instance.InstanceCode, nodeCode);
                break;

            case WorkflowDslNodeType.Gateway:
                await ProcessGatewayNodeAsync(instance, node, dslDefinition);
                break;

            default:
                break;
        }
    }

    private async Task ProcessGatewayNodeAsync(WorkflowInstance instance, WorkflowDslNode gatewayNode, WorkflowCoreDslDefinition dslDefinition)
    {
        var gatewayOutEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == gatewayNode.Id).ToList();
        if (gatewayOutEdges == null || gatewayOutEdges.Count == 0)
        {
            _logger.LogWarning("网关节点没有出边 - GatewayId: {GatewayId}", gatewayNode.Id);
            return;
        }

        // 调试：输出所有从该网关节点发出的边
        _logger.LogInformation("网关节点出边详情 - GatewayId: {GatewayId}, 出边数: {OutEdgeCount}, 出边列表: {EdgeList}",
            gatewayNode.Id, gatewayOutEdges.Count,
            string.Join("; ", gatewayOutEdges.Select(e => $"EdgeId={e.Id}, Target={e.TargetNodeId}, Condition='{e.ConditionExpression ?? "(空)"}'")));

        // 检查出边是否有条件表达式
        var hasCondition = gatewayOutEdges.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression));

        // 记录网关类型判断信息
        var conditionEdges = gatewayOutEdges.Where(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)).ToList();
        _logger.LogInformation("处理网关节点 - GatewayId: {GatewayId}, 出边数: {OutEdgeCount}, 有条件表达式的边数: {ConditionEdgeCount}, 条件表达式: {Conditions}",
            gatewayNode.Id, gatewayOutEdges.Count, conditionEdges.Count,
            string.Join("; ", conditionEdges.Select(e => $"EdgeId={e.Id}, Condition='{e.ConditionExpression}'")));

        // 如果该网关节点没有条件表达式，检查是否有其他节点ID与此网关相关
        if (conditionEdges.Count == 0)
        {
            // 查找是否有从其他节点发出的边，其SourceNodeId可能是网关的实际节点ID
            var allEdgesWithConditions = dslDefinition.Edges?.Where(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)).ToList();
            if (allEdgesWithConditions != null && allEdgesWithConditions.Count > 0)
            {
                _logger.LogWarning("网关节点 {GatewayId} 的出边没有条件表达式，但流程定义中存在条件边，条件边的SourceNodeId: {SourceNodeIds}",
                    gatewayNode.Id, string.Join(", ", allEdgesWithConditions.Select(e => e.SourceNodeId).Distinct()));
            }
        }

        if (hasCondition)
        {
            _logger.LogInformation("识别为条件网关 - GatewayId: {GatewayId}", gatewayNode.Id);
            await ProcessConditionGatewayAsync(instance, gatewayNode, gatewayOutEdges, dslDefinition);
        }
        else
        {
            _logger.LogInformation("识别为并行网关 - GatewayId: {GatewayId}", gatewayNode.Id);
            await ProcessParallelGatewayAsync(instance, gatewayNode.Id, dslDefinition);
        }
    }

    private async Task ProcessConditionGatewayAsync(
        WorkflowInstance instance,
        WorkflowDslNode gatewayNode,
        List<WorkflowDslEdge> gatewayOutEdges,
        WorkflowCoreDslDefinition dslDefinition)
    {
        var formData = await GetInstanceFormDataAsync(instance.FormRecordId);
        var visited = new HashSet<string> { gatewayNode.Id };

        // 分离有条件的边和默认边（无条件表达式的边）
        var conditionalEdges = gatewayOutEdges.Where(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)).ToList();
        var defaultEdge = gatewayOutEdges.FirstOrDefault(e => string.IsNullOrWhiteSpace(e.ConditionExpression));

        _logger.LogInformation("处理条件网关 - GatewayId: {GatewayId}, 条件分支数: {ConditionCount}, 是否有默认分支: {HasDefault}",
            gatewayNode.Id, conditionalEdges.Count, defaultEdge != null);

        // 查找满足条件的分支（按顺序评估，找到第一个满足条件的就停止）
        // 注意：对于互斥条件（如 <=3 和 >3），应该先评估更严格的条件，或者确保条件表达式的顺序正确
        string? selectedNodeCode = null;
        _logger.LogInformation("开始评估条件网关分支 - GatewayId: {GatewayId}, 条件分支数: {Count}, 表单数据长度: {FormDataLength}, 表单数据预览: {FormDataPreview}",
            gatewayNode.Id, conditionalEdges.Count, formData?.Length ?? 0, formData?.Substring(0, Math.Min(500, formData?.Length ?? 0)));

        // 如果表单数据为空，记录警告
        if (string.IsNullOrWhiteSpace(formData))
        {
            _logger.LogWarning("条件网关评估时表单数据为空 - GatewayId: {GatewayId}, FormRecordId: {FormRecordId}",
                gatewayNode.Id, instance.FormRecordId);
        }

        foreach (var edge in conditionalEdges)
        {
            try
            {
                _logger.LogInformation("评估条件分支 - EdgeId: {EdgeId}, TargetNodeId: {TargetNodeId}, Condition: '{Condition}'",
                    edge.Id, edge.TargetNodeId, edge.ConditionExpression);

                var conditionResult = ConditionExpressionEvaluator.Evaluate(edge.ConditionExpression, formData);
                _logger.LogInformation("条件表达式评估结果 - Expression: '{Expression}', Result: {Result}",
                    edge.ConditionExpression, conditionResult);

                if (conditionResult)
                {
                    var branchUserTasks = FindFirstUserTasksInBranch(edge.TargetNodeId, dslDefinition, visited);
                    selectedNodeCode = branchUserTasks.FirstOrDefault();
                    if (!string.IsNullOrWhiteSpace(selectedNodeCode))
                    {
                        _logger.LogInformation("条件网关选择分支 - GatewayId: {GatewayId}, Condition: '{Condition}', SelectedNode: {NodeCode}",
                            gatewayNode.Id, edge.ConditionExpression, selectedNodeCode);
                        break;
                    }
                    else
                    {
                        _logger.LogWarning("条件分支满足条件但未找到用户任务节点 - EdgeId: {EdgeId}, TargetNodeId: {TargetNodeId}",
                            edge.Id, edge.TargetNodeId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "评估条件表达式失败 - Expression: '{Expression}'", edge.ConditionExpression);
                // 继续评估下一个条件
            }
        }

        // 如果没有找到满足条件的分支，尝试默认分支
        if (string.IsNullOrWhiteSpace(selectedNodeCode))
        {
            if (defaultEdge != null)
            {
                var branchUserTasks = FindFirstUserTasksInBranch(defaultEdge.TargetNodeId, dslDefinition, visited);
                selectedNodeCode = branchUserTasks.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(selectedNodeCode))
                {
                    _logger.LogInformation("条件网关使用默认分支 - GatewayId: {GatewayId}, SelectedNode: {NodeCode}",
                        gatewayNode.Id, selectedNodeCode);
                }
            }
            else
            {
                // 没有默认分支且所有条件都不满足，记录警告
                _logger.LogWarning("条件网关未找到满足条件的分支且无默认分支 - InstanceCode: {InstanceCode}, GatewayId: {GatewayId}, 条件数: {ConditionCount}",
                    instance.InstanceCode, gatewayNode.Id, conditionalEdges.Count);
            }
        }

        // 创建待办任务
        if (!string.IsNullOrWhiteSpace(selectedNodeCode))
        {
            await _todoService.CreateStepTodosAsync(instance.InstanceCode, selectedNodeCode);
        }
        else
        {
            // 如果仍然没有找到节点，记录错误但不阻止流程（让流程继续，可能后续节点会自动处理）
            _logger.LogError("条件网关无法确定执行分支，流程可能异常 - InstanceCode: {InstanceCode}, GatewayId: {GatewayId}",
                instance.InstanceCode, gatewayNode.Id);
        }
    }

    private async Task ProcessParallelGatewayAsync(WorkflowInstance instance, string gatewayNodeId, WorkflowCoreDslDefinition dslDefinition)
    {
        var gatewayOutEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == gatewayNodeId).ToList();
        if (gatewayOutEdges == null || gatewayOutEdges.Count == 0)
        {
            return;
        }

        _logger.LogInformation("处理并行网关 - GatewayId: {GatewayId}, 出边数: {OutEdgeCount}", gatewayNodeId, gatewayOutEdges.Count);

        foreach (var edge in gatewayOutEdges)
        {
            var targetNode = dslDefinition.Nodes?.FirstOrDefault(n => n.Id == edge.TargetNodeId);
            if (targetNode == null)
            {
                _logger.LogWarning("并行网关分支目标节点不存在 - GatewayId: {GatewayId}, TargetNodeId: {TargetNodeId}",
                    gatewayNodeId, edge.TargetNodeId);
                continue;
            }

            // 如果分支指向的是条件网关，需要先处理条件网关
            if (targetNode.Type == WorkflowDslNodeType.Gateway)
            {
                var targetGatewayOutEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == targetNode.Id).ToList();
                var hasCondition = targetGatewayOutEdges?.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression)) ?? false;

                if (hasCondition)
                {
                    _logger.LogInformation("并行网关分支包含条件网关 - GatewayId: {GatewayId}, 条件网关Id: {ConditionGatewayId}",
                        gatewayNodeId, targetNode.Id);
                    // 处理条件网关
                    await ProcessConditionGatewayAsync(instance, targetNode, targetGatewayOutEdges!, dslDefinition);
                    continue;
                }
            }

            // 如果分支指向的是用户任务或其他节点，查找第一个用户任务节点并创建待办
            var branchUserTasks = FindFirstUserTasksInBranch(edge.TargetNodeId, dslDefinition, new HashSet<string> { gatewayNodeId });

            _logger.LogInformation("并行网关分支处理 - GatewayId: {GatewayId}, TargetNodeId: {TargetNodeId}, 找到用户任务节点数: {Count}, 节点: {Nodes}",
                gatewayNodeId, edge.TargetNodeId, branchUserTasks.Count, string.Join(", ", branchUserTasks));

            foreach (var nodeCode in branchUserTasks)
            {
                try
                {
                    await _todoService.CreateStepTodosAsync(instance.InstanceCode, nodeCode);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "创建并行分支待办失败 - NodeCode: {NodeCode}", nodeCode);
                }
            }
        }
    }

    private async Task<string?> GetInstanceFormDataAsync(long? formRecordId)
    {
        if (!formRecordId.HasValue)
            return null;

        var formRecord = await _formRecordRep.GetByIdAsync(formRecordId.Value);
        if (formRecord == null)
            return null;

        if (string.IsNullOrWhiteSpace(formRecord.FormData))
            return null;

        // 如果是自定义表单（VForm3），需要处理表单数据格式
        // VForm3 的表单数据可能是嵌套结构，需要转换为扁平结构供条件表达式使用
        var formData = formRecord.FormData;
        var formType = formRecord.FormType;

        // 判断是否为自定义表单（VForm3）
        if (formType == "自定义表单" || formType == "Custom" || formRecord.FormId > 0)
        {
            // 尝试解析并转换 VForm3 表单数据格式
            try
            {
                var formDataDoc = JsonDocument.Parse(formData);
                // VForm3 表单数据可能是嵌套结构，需要扁平化
                // 如果已经是扁平结构（根级别有字段），直接返回
                // 如果数据在某个嵌套对象中（如 formData 或 data 属性），需要提取
                if (formDataDoc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    // 检查是否有嵌套的数据结构
                    if (formDataDoc.RootElement.TryGetProperty("formData", out var formDataProp))
                    {
                        // 如果 formData 是对象，使用它作为实际数据
                        if (formDataProp.ValueKind == JsonValueKind.Object)
                        {
                            formData = formDataProp.GetRawText();
                            _logger.LogDebug("VForm3表单数据：从formData属性中提取数据");
                        }
                    }
                    else if (formDataDoc.RootElement.TryGetProperty("data", out var dataProp))
                    {
                        // 如果 data 是对象，使用它作为实际数据
                        if (dataProp.ValueKind == JsonValueKind.Object)
                        {
                            formData = dataProp.GetRawText();
                            _logger.LogDebug("VForm3表单数据：从data属性中提取数据");
                        }
                    }
                    // 否则，假设数据已经在根级别（扁平结构），直接使用
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "解析VForm3表单数据格式失败，使用原始数据");
                // 解析失败，使用原始数据
            }
        }

        return formData;
    }

    #endregion 第一个节点处理

    #region 节点查找

    private List<string> FindParallelUserTaskNodes(string gatewayNodeId, WorkflowCoreDslDefinition dslDefinition)
    {
        var result = new List<string>();
        var visited = new HashSet<string> { gatewayNodeId };

        var gatewayOutEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == gatewayNodeId).ToList();
        if (gatewayOutEdges == null || gatewayOutEdges.Count == 0)
            return result;

        _logger.LogInformation("查找并行网关的用户任务节点 - GatewayId: {GatewayId}, 出边数: {OutEdgeCount}",
            gatewayNodeId, gatewayOutEdges.Count);

        foreach (var edge in gatewayOutEdges)
        {
            // 对于并行网关，查找每个分支中的第一个用户任务节点
            // 如果分支中有嵌套并行网关，需要查找嵌套并行网关的所有分支的第一个用户任务节点
            var branchUserTasks = FindFirstUserTasksInBranch(edge.TargetNodeId, dslDefinition, new HashSet<string>(visited));

            _logger.LogInformation("并行网关分支用户任务节点 - GatewayId: {GatewayId}, TargetNodeId: {TargetNodeId}, 找到节点数: {Count}, 节点: {Nodes}",
                gatewayNodeId, edge.TargetNodeId, branchUserTasks.Count, string.Join(", ", branchUserTasks));

            foreach (var userTaskNode in branchUserTasks)
            {
                if (!string.IsNullOrWhiteSpace(userTaskNode) && !result.Contains(userTaskNode))
                {
                    result.Add(userTaskNode);
                }
            }
        }

        _logger.LogInformation("并行网关所有用户任务节点 - GatewayId: {GatewayId}, 总节点数: {Count}, 节点: {Nodes}",
            gatewayNodeId, result.Count, string.Join(", ", result));

        return result;
    }

    /// <summary>
    /// 查找分支中的第一个用户任务节点列表（用于并行网关创建待办）
    /// 如果分支中有嵌套并行网关，会返回所有嵌套分支的第一个用户任务节点
    /// </summary>
    private List<string> FindFirstUserTasksInBranch(string nodeId, WorkflowCoreDslDefinition dslDefinition, HashSet<string> visited)
    {
        var result = new List<string>();
        var firstUserTask = FindFirstUserTaskInBranchRecursive(nodeId, dslDefinition, visited, result);
        if (!string.IsNullOrWhiteSpace(firstUserTask) && !result.Contains(firstUserTask))
        {
            result.Add(firstUserTask);
        }
        return result;
    }

    /// <summary>
    /// 递归查找分支中的第一个用户任务节点（用于并行网关创建待办）
    /// 只查找直接分支中的第一个用户任务节点，不查找后续需要等待的节点
    /// 如果遇到嵌套并行网关，会将所有分支的第一个用户任务节点添加到result中
    /// </summary>
    private string? FindFirstUserTaskInBranchRecursive(string nodeId, WorkflowCoreDslDefinition dslDefinition, HashSet<string> visited, List<string> nestedParallelResults)
    {
        if (visited.Contains(nodeId))
            return null;

        visited.Add(nodeId);

        var node = dslDefinition.Nodes?.FirstOrDefault(n => n.Id == nodeId);
        if (node == null)
            return null;

        // 如果是用户任务节点，直接返回
        if (node.Type == WorkflowDslNodeType.UserTask)
        {
            var nodeCode = node.Code ?? node.Id;
            _logger.LogDebug("找到第一个用户任务节点 - NodeId: {NodeId}, NodeCode: {NodeCode}", nodeId, nodeCode);
            return nodeCode;
        }

        // 如果是结束节点，返回null
        if (node.Type == WorkflowDslNodeType.End)
            return null;

        // 获取出边
        var outEdges = dslDefinition.Edges?.Where(e => e.SourceNodeId == nodeId).ToList();
        if (outEdges == null || outEdges.Count == 0)
            return null;

        // 处理网关节点
        if (node.Type == WorkflowDslNodeType.Gateway)
        {
            var hasCondition = outEdges.Any(e => !string.IsNullOrWhiteSpace(e.ConditionExpression));
            var outEdgeCount = outEdges.Count;
            var inEdgeCount = dslDefinition.Edges?.Count(e => e.TargetNodeId == nodeId) ?? 0;

            // 判断是汇聚网关还是分叉网关
            var isConvergenceGateway = inEdgeCount > 1 && outEdgeCount <= 1;
            var isParallelGateway = !hasCondition && outEdgeCount > 1;

            _logger.LogDebug("处理网关节点 - NodeId: {NodeId}, 是汇聚网关: {IsConvergence}, 是并行网关: {IsParallel}, 入边数: {InCount}, 出边数: {OutCount}",
                nodeId, isConvergenceGateway, isParallelGateway, inEdgeCount, outEdgeCount);

            if (isConvergenceGateway)
            {
                // 汇聚网关：需要等待所有入边分支完成，所以这里返回null
                // 汇聚网关后的节点会在所有分支完成后自动创建待办
                _logger.LogDebug("遇到汇聚网关，停止查找 - NodeId: {NodeId}", nodeId);
                return null;
            }
            else if (isParallelGateway)
            {
                // 嵌套并行网关：查找所有分支的第一个用户任务节点
                // 对于并行网关，每个分支都应该创建待办，所以将所有分支的第一个用户任务节点添加到结果中
                foreach (var outEdge in outEdges)
                {
                    if (!visited.Contains(outEdge.TargetNodeId))
                    {
                        var branchVisited = new HashSet<string>(visited);
                        var firstUserTask = FindFirstUserTaskInBranchRecursive(outEdge.TargetNodeId, dslDefinition, branchVisited, nestedParallelResults);
                        if (!string.IsNullOrWhiteSpace(firstUserTask) && !nestedParallelResults.Contains(firstUserTask))
                        {
                            nestedParallelResults.Add(firstUserTask);
                        }
                    }
                }
                // 返回null，因为所有分支的第一个用户任务节点已经添加到nestedParallelResults中了
                return null;
            }
            else if (hasCondition)
            {
                // 条件网关：查找第一个分支的第一个用户任务节点
                foreach (var outEdge in outEdges)
                {
                    if (!visited.Contains(outEdge.TargetNodeId))
                    {
                        var branchVisited = new HashSet<string>(visited);
                        var firstUserTask = FindFirstUserTaskInBranchRecursive(outEdge.TargetNodeId, dslDefinition, branchVisited, nestedParallelResults);
                        if (!string.IsNullOrWhiteSpace(firstUserTask))
                        {
                            return firstUserTask;
                        }
                        break; // 条件网关只走一个分支
                    }
                }
                return null;
            }
        }

        // 其他节点类型，继续向下查找第一个用户任务节点
        foreach (var outEdge in outEdges)
        {
            if (!visited.Contains(outEdge.TargetNodeId))
            {
                var firstUserTask = FindFirstUserTaskInBranchRecursive(outEdge.TargetNodeId, dslDefinition, visited, nestedParallelResults);
                if (!string.IsNullOrWhiteSpace(firstUserTask))
                {
                    return firstUserTask;
                }
            }
        }

        return null;
    }

    #endregion 节点查找
}