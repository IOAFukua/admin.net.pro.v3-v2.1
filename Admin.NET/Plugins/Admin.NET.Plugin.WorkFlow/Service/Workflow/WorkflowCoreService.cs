// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任。

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WorkflowCore.Interface;
using WorkflowCore.Models;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// WorkflowCore 服务包装器
/// </summary>
public interface IWorkflowCoreService
{
    Task RegisterWorkflowAsync(string workflowCode, string definitionJson);

    Task<string> StartWorkflowAsync(string workflowCode, string instanceCode, object? initialData = null);

    Task PublishEventAsync(string instanceCode, string eventName, string eventKey, object? eventData = null);

    Task TerminateWorkflowAsync(string instanceCode);

    Task SuspendWorkflowAsync(string instanceCode);

    Task ResumeWorkflowAsync(string instanceCode);

    Task<WorkflowStatus> GetWorkflowStatusAsync(string instanceCode);

    Task<string?> GetWorkflowInstanceIdByReferenceAsync(string reference);
}

/// <summary>
/// WorkflowCore 服务实现
/// </summary>
public class WorkflowCoreService : IWorkflowCoreService, ISingleton
{
    private readonly IWorkflowHost _workflowHost;
    private readonly IWorkflowRegistry _workflowRegistry;
    private readonly IPersistenceProvider _persistenceProvider;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<WorkflowCoreService> _logger;

    public WorkflowCoreService(
        IWorkflowHost workflowHost,
        IWorkflowRegistry workflowRegistry,
        IPersistenceProvider persistenceProvider,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<WorkflowCoreService> logger)
    {
        _workflowHost = workflowHost;
        _workflowRegistry = workflowRegistry;
        _persistenceProvider = persistenceProvider;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    #region 公共方法

    /// <summary>
    /// 注册工作流定义
    /// </summary>
    public async Task RegisterWorkflowAsync(string workflowCode, string definitionJson)
    {
        ValidateNotEmpty(workflowCode, "工作流编码");
        ValidateNotEmpty(definitionJson, "工作流定义JSON");

        try
        {
            var definition = await GetRepositoryResultAsync<SqlSugarRepository<WorkflowDefinition>, WorkflowDefinition>(
                rep => rep.GetFirstAsync(d => d.WorkflowCode == workflowCode && d.IsActive == true));

            if (definition == null)
                throw Oops.Bah($"工作流定义不存在：{workflowCode}");

            var dslDefinition = System.Text.Json.JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(
                definitionJson,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw Oops.Bah("工作流定义JSON解析失败");

            var version = dslDefinition.Version;
            if (_workflowRegistry.IsRegistered(workflowCode, version))
            {
                _workflowRegistry.DeregisterWorkflow(workflowCode, version);
            }

            var workflowBuilder = new DynamicWorkflowBuilder(workflowCode, dslDefinition);
            var workflow = workflowBuilder.Build();
            _workflowRegistry.RegisterWorkflow(workflow);
        }
        catch (Exception ex) when (ex is not AppFriendlyException)
        {
            throw Oops.Oh($"注册工作流失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 启动工作流实例
    /// </summary>
    public async Task<string> StartWorkflowAsync(string workflowCode, string instanceCode, object? initialData = null)
    {
        ValidateNotEmpty(workflowCode, "工作流编码");
        ValidateNotEmpty(instanceCode, "实例编码");

        try
        {
            var definition = await GetRepositoryResultAsync<SqlSugarRepository<WorkflowDefinition>, WorkflowDefinition>(
                rep => rep.GetFirstAsync(d => d.WorkflowCode == workflowCode && d.IsActive == true))
                ?? throw Oops.Bah($"工作流定义不存在或未激活：{workflowCode}");

            if (!_workflowRegistry.IsRegistered(workflowCode, definition.Version))
            {
                await RegisterWorkflowAsync(workflowCode, definition.DefinitionJson);
            }

            var workflowData = BuildWorkflowData(workflowCode, instanceCode, initialData);
            var workflowInstanceId = await _workflowHost.StartWorkflow(workflowCode, workflowData, instanceCode);

            if (string.IsNullOrWhiteSpace(workflowInstanceId) || !Guid.TryParse(workflowInstanceId, out _))
            {
                throw Oops.Oh($"启动工作流实例失败：返回的实例ID无效 - InstanceCode: {instanceCode}");
            }

            return workflowInstanceId;
        }
        catch (Exception ex) when (ex is not AppFriendlyException)
        {
            var errorMessage = BuildErrorMessage(ex);
            throw Oops.Oh($"启动工作流实例失败：{errorMessage}");
        }
    }

    /// <summary>
    /// 发布事件推进流程
    /// </summary>
    public async Task PublishEventAsync(string instanceCode, string eventName, string eventKey, object? eventData = null)
    {
        ValidateNotEmpty(instanceCode, "实例编码");
        ValidateNotEmpty(eventName, "事件名称");
        ValidateNotEmpty(eventKey, "事件标识");

        try
        {
            var finalEventKey = WorkflowEventKeyHelper.Build(instanceCode, eventKey);

            var eventDataToPublish = eventData ?? new Dictionary<string, object>();
            await _workflowHost.PublishEvent(eventName, finalEventKey, eventDataToPublish);

            // 恢复工作流实例
            var instance = await GetRepositoryResultAsync<SqlSugarRepository<WorkflowInstance>, WorkflowInstance>(
                rep => rep.GetFirstAsync(i => i.InstanceCode == instanceCode));

            if (instance != null && !string.IsNullOrWhiteSpace(instance.WorkflowCoreInstanceId))
            {
                await _workflowHost.ResumeWorkflow(instance.WorkflowCoreInstanceId);
            }
        }
        catch (Exception ex) when (ex is not AppFriendlyException)
        {
            throw Oops.Oh($"发布事件失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 终止工作流实例
    /// </summary>
    public async Task TerminateWorkflowAsync(string instanceCode)
    {
        var workflowCoreInstanceId = await GetValidWorkflowCoreInstanceIdAsync(instanceCode, allowEmpty: true);
        if (string.IsNullOrWhiteSpace(workflowCoreInstanceId))
        {
            return;
        }

        try
        {
            await _workflowHost.TerminateWorkflow(workflowCoreInstanceId);
        }
        catch (Exception ex) when (ex is not AppFriendlyException)
        {
            throw Oops.Oh($"终止工作流实例失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 暂停工作流实例
    /// </summary>
    public async Task SuspendWorkflowAsync(string instanceCode)
    {
        var workflowCoreInstanceId = await GetValidWorkflowCoreInstanceIdAsync(instanceCode);

        try
        {
            await _workflowHost.SuspendWorkflow(workflowCoreInstanceId);
        }
        catch (Exception ex) when (ex is not AppFriendlyException)
        {
            throw Oops.Oh($"暂停工作流实例失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 恢复工作流实例
    /// </summary>
    public async Task ResumeWorkflowAsync(string instanceCode)
    {
        var workflowCoreInstanceId = await GetValidWorkflowCoreInstanceIdAsync(instanceCode);

        try
        {
            await _workflowHost.ResumeWorkflow(workflowCoreInstanceId);
        }
        catch (Exception ex) when (ex is not AppFriendlyException)
        {
            throw Oops.Oh($"恢复工作流实例失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 获取工作流实例状态
    /// </summary>
    public async Task<WorkflowStatus> GetWorkflowStatusAsync(string instanceCode)
    {
        ValidateNotEmpty(instanceCode, "实例编码");

        try
        {
            var instance = await GetRepositoryResultAsync<SqlSugarRepository<WorkflowInstance>, WorkflowInstance>(
                rep => rep.GetFirstAsync(i => i.InstanceCode == instanceCode))
                ?? throw Oops.Bah($"工作流实例不存在：{instanceCode}");

            var workflowCoreInstanceId = !string.IsNullOrWhiteSpace(instance.WorkflowCoreInstanceId)
                ? instance.WorkflowCoreInstanceId
                : await GetWorkflowInstanceIdByReferenceAsync(instanceCode);

            var workflowInstance = !string.IsNullOrWhiteSpace(workflowCoreInstanceId)
                ? await _persistenceProvider.GetWorkflowInstance(workflowCoreInstanceId)
                : null;
            return workflowInstance?.Status ?? (WorkflowStatus)instance.Status;
        }
        catch (Exception ex) when (ex is not AppFriendlyException)
        {
            throw Oops.Oh($"获取工作流实例状态失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 根据 Reference（InstanceCode）查询 WorkflowCore 的实例ID
    /// </summary>
    public async Task<string?> GetWorkflowInstanceIdByReferenceAsync(string reference)
    {
        // 方法1：通过 IPersistenceProvider 查询
        var instanceId = await TryGetInstanceIdFromPersistenceAsync(reference);
        if (!string.IsNullOrWhiteSpace(instanceId)) return instanceId;

        // 方法2：通过数据库查询
        instanceId = await TryGetInstanceIdFromDatabaseAsync(reference);
        if (!string.IsNullOrWhiteSpace(instanceId)) return instanceId;

        return null;
    }

    #endregion 公共方法

    #region 私有辅助方法

    private static void ValidateNotEmpty(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw Oops.Bah($"{paramName}不能为空");
    }

    private async Task<TResult> GetRepositoryResultAsync<T, TResult>(Func<T, Task<TResult>> action) where T : notnull
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<T>();
        return await action(repository);
    }

    private static WorkflowData BuildWorkflowData(string workflowCode, string instanceCode, object? initialData)
    {
        var workflowData = new WorkflowData
        {
            InstanceCode = instanceCode,
            WorkflowCode = workflowCode,
            BusinessData = initialData
        };

        if (initialData is Dictionary<string, object?> dictData)
        {
            foreach (var kvp in dictData)
            {
                workflowData.Variables[kvp.Key] = kvp.Value;
            }
        }

        return workflowData;
    }

    private static string BuildErrorMessage(Exception ex)
    {
        var errorMessage = ex.Message;
        if (ex.InnerException != null)
        {
            errorMessage = $"{ex.Message} | InnerException: {ex.InnerException.Message}";
            if (ex.InnerException.Message.Contains("Duplicate entry") || ex.InnerException.Message.Contains("UNIQUE"))
            {
                errorMessage += " | 可能原因：工作流实例已存在（InstanceId 冲突）";
            }
        }
        return errorMessage;
    }

    /// <summary>
    /// 获取并验证 WorkflowCoreInstanceId
    /// </summary>
    private async Task<string> GetValidWorkflowCoreInstanceIdAsync(string instanceCode, bool allowEmpty = false)
    {
        ValidateNotEmpty(instanceCode, "实例编码");

        var instance = await GetRepositoryResultAsync<SqlSugarRepository<WorkflowInstance>, WorkflowInstance>(
            rep => rep.GetFirstAsync(i => i.InstanceCode == instanceCode));

        if (instance == null)
        {
            if (allowEmpty) return string.Empty;
            throw Oops.Bah($"工作流实例不存在：{instanceCode}");
        }

        var workflowCoreInstanceId = instance.WorkflowCoreInstanceId;
        if (string.IsNullOrWhiteSpace(workflowCoreInstanceId))
        {
            workflowCoreInstanceId = await GetWorkflowInstanceIdByReferenceAsync(instanceCode);
        }

        if (string.IsNullOrWhiteSpace(workflowCoreInstanceId))
        {
            if (allowEmpty) return string.Empty;
            throw Oops.Bah($"无法获取 WorkflowCoreInstanceId：{instanceCode}");
        }

        if (!Guid.TryParse(workflowCoreInstanceId, out _))
        {
            throw Oops.Bah($"WorkflowCoreInstanceId 不是有效的 Guid 格式：{workflowCoreInstanceId}");
        }

        return workflowCoreInstanceId;
    }

    private async Task<string?> TryGetInstanceIdFromPersistenceAsync(string reference)
    {
        try
        {
            var workflowInstance = await _persistenceProvider.GetWorkflowInstance(reference);
            if (workflowInstance != null && !string.IsNullOrWhiteSpace(workflowInstance.Id))
            {
                return workflowInstance.Id;
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "[WorkflowCoreService] 通过 IPersistenceProvider 查询失败 - Reference: {Reference}", reference);
        }
        return null;
    }

    private async Task<string?> TryGetInstanceIdFromDatabaseAsync(string reference)
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>();

            // 方式1：通过 Reference 字段查询。StartWorkflow 第三个参数会写入 Reference。
            var instanceId = await db.Queryable<WorkflowCoreWorkflow>()
                .Where(u => u.Reference == reference)
                .OrderBy(u => u.CreateTime, OrderByType.Desc)
                .Select(u => u.InstanceId)
                .FirstAsync();

            if (!string.IsNullOrWhiteSpace(instanceId))
            {
                return instanceId;
            }

            // 方式2：通过 Data 字段模糊查询
            instanceId = await db.Queryable<WorkflowCoreWorkflow>()
                .Where(u => u.Data != null && u.Data.Contains(reference))
                .OrderBy(u => u.CreateTime, OrderByType.Desc)
                .Select(u => u.InstanceId)
                .FirstAsync();

            if (!string.IsNullOrWhiteSpace(instanceId))
            {
                return instanceId;
            }

            // 方式3：从 WorkFlowInstance 表获取
            var instance = await GetRepositoryResultAsync<SqlSugarRepository<WorkflowInstance>, WorkflowInstance>(
                rep => rep.GetFirstAsync(i => i.InstanceCode == reference));

            if (instance != null && !string.IsNullOrWhiteSpace(instance.WorkflowCoreInstanceId))
            {
                return instance.WorkflowCoreInstanceId;
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "[WorkflowCoreService] 从数据库查询失败 - Reference: {Reference}", reference);
        }
        return null;
    }

    #endregion 私有辅助方法
}