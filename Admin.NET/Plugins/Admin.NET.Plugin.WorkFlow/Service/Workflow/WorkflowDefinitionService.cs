// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流定义服务
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 20, Description = "工作流定义管理")]
[Route("api/workflow")]
public partial class WorkflowDefinitionService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<WorkflowDefinition> _definitionRep;
    private readonly SqlSugarRepository<WorkflowFlow> _flowRep;
    private readonly ILogicFlowConverter _logicFlowConverter;
    private readonly IWorkflowCoreService _workflowCoreService;
    private readonly ILogger<WorkflowDefinitionService> _logger;

    public WorkflowDefinitionService(
        SqlSugarRepository<WorkflowDefinition> definitionRep,
        SqlSugarRepository<WorkflowFlow> flowRep,
        ILogicFlowConverter logicFlowConverter,
        IWorkflowCoreService workflowCoreService,
        ILogger<WorkflowDefinitionService> logger)
    {
        _definitionRep = definitionRep;
        _flowRep = flowRep;
        _logicFlowConverter = logicFlowConverter;
        _workflowCoreService = workflowCoreService;
        _logger = logger;
    }

    /// <summary>
    /// 注册 / 发布工作流定义
    /// </summary>
    [HttpPost("registerWorkflow")]
    [UnitOfWork]
    public async Task<string> RegisterWorkflow([FromBody] RegisterWorkflowInput input)
    {
        var flow = await _flowRep.GetByIdAsync(input.FlowId) ?? throw Oops.Bah("流程不存在");
        if (flow.Status <= 0)
            throw Oops.Bah("流程未启用，无法发布");

        if (string.IsNullOrWhiteSpace(flow.FlowJson) && string.IsNullOrWhiteSpace(input.LogicFlowJson))
            throw Oops.Bah("请先在设计器中保存流程，再进行发布");

        var workflowCode = string.IsNullOrWhiteSpace(input.WorkflowCode)
            ? $"WF_{(string.IsNullOrWhiteSpace(flow.Code) ? flow.Id.ToString() : flow.Code)}_{DateTime.Now:yyyyMMddHHmmss}"
            : input.WorkflowCode.Trim();

        var lastVersion = await _definitionRep.AsQueryable()
            .Where(u => u.FlowId == flow.Id)
            .MaxAsync(u => (int?)u.Version) ?? 0;
        var nextVersion = lastVersion + 1;

        var logicFlowJson = string.IsNullOrWhiteSpace(input.LogicFlowJson) ? flow.FlowJson : input.LogicFlowJson;
        if (string.IsNullOrWhiteSpace(logicFlowJson))
            throw Oops.Bah("流程设计数据为空，无法生成定义");

        var metadata = new WorkflowDslMetadata
        {
            WorkflowCode = workflowCode,
            FlowCode = string.IsNullOrWhiteSpace(flow.Code) ? flow.Id.ToString() : flow.Code,
            FlowName = flow.Name,
            Version = nextVersion <= 0 ? 1 : nextVersion
        };

        var convertResult = string.IsNullOrWhiteSpace(input.DefinitionJson)
            ? _logicFlowConverter.Convert(logicFlowJson, metadata)
            : new LogicFlowConvertResult
            {
                Definition = new WorkflowCoreDslDefinition
                {
                    WorkflowCode = metadata.WorkflowCode,
                    FlowCode = metadata.FlowCode,
                    FlowName = metadata.FlowName,
                    Version = metadata.Version
                },
                DslJson = input.DefinitionJson
            };

        var entity = new WorkflowDefinition
        {
            FlowId = flow.Id,
            FlowCode = string.IsNullOrWhiteSpace(flow.Code) ? flow.Id.ToString() : flow.Code,
            WorkflowCode = workflowCode,
            Version = metadata.Version,
            LogicFlowJson = logicFlowJson,
            DefinitionJson = convertResult.DslJson,
            PublishedTime = DateTime.Now,
            IsActive = input.IsActive ?? true,
            IsLatest = true,
            Remark = BuildRemark(input.Remark, convertResult.Definition.Warnings)
        };

        await _definitionRep.AsUpdateable()
            .SetColumns(u => new WorkflowDefinition { IsLatest = false })
            .Where(u => u.FlowId == flow.Id)
            .ExecuteCommandAsync();

        entity.Id = await _definitionRep.AsInsertable(entity).ExecuteReturnSnowflakeIdAsync();

        flow.LatestDefinitionId = entity.Id;
        await _flowRep.AsUpdateable(flow)
            .UpdateColumns(u => new { u.LatestDefinitionId })
            .ExecuteCommandAsync();

        // 注册工作流到 WorkflowCore
        if (entity.IsActive)
        {
            try
            {
                await _workflowCoreService.RegisterWorkflowAsync(workflowCode, entity.DefinitionJson);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "注册工作流到 WorkflowCore 失败 - WorkflowCode: {WorkflowCode}", workflowCode);
                throw;
            }
        }

        return workflowCode;
    }

    /// <summary>
    /// 获取定义分页
    /// </summary>
    [HttpGet("definitions")]
    public async Task<SqlSugarPagedList<WorkflowDefinitionOutput>> Page([FromQuery] WorkflowDefinitionPageInput input)
    {
        return await BuildDefinitionQuery()
            .WhereIF(input.FlowId.HasValue, (d, f) => d.FlowId == input.FlowId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.FlowCode), (d, f) => d.FlowCode == input.FlowCode)
            .WhereIF(input.IsActive.HasValue, (d, f) => d.IsActive == input.IsActive.Value)
            .WhereIF(input.OnlyLatest != false, (d, f) => d.IsLatest == true)
            .WhereIF(!string.IsNullOrWhiteSpace(input.BusinessModule), (d, f) => f.BusinessModule == input.BusinessModule)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                (d, f) => d.WorkflowCode.Contains(input.Keyword) || d.Remark.Contains(input.Keyword) || f.Name.Contains(input.Keyword))
            .OrderBy((d, f) => d.CreateTime, OrderByType.Desc)
            .Select((d, f) => new WorkflowDefinitionOutput
            {
                Id = d.Id,
                FlowId = d.FlowId,
                FlowCode = d.FlowCode,
                WorkflowCode = d.WorkflowCode,
                FlowName = f.Name,
                Category = f.Category,
                BusinessModule = f.BusinessModule,
                Version = d.Version,
                IsActive = d.IsActive,
                IsLatest = d.IsLatest,
                PublishedTime = d.PublishedTime,
                LogicFlowJson = d.LogicFlowJson,
                DefinitionJson = d.DefinitionJson,
                Remark = d.Remark
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 获取定义详情
    /// </summary>
    [HttpGet("definitions/detail")]
    public async Task<WorkflowDefinitionOutput> Detail([FromQuery] WorkflowDefinitionDetailInput input)
    {
        var result = await BuildDefinitionQuery()
            .Where((d, f) => d.Id == input.Id)
            .Select((d, f) => new WorkflowDefinitionOutput
            {
                Id = d.Id,
                FlowId = d.FlowId,
                FlowCode = d.FlowCode,
                WorkflowCode = d.WorkflowCode,
                FlowName = f.Name,
                Category = f.Category,
                BusinessModule = f.BusinessModule,
                Version = d.Version,
                IsActive = d.IsActive,
                IsLatest = d.IsLatest,
                PublishedTime = d.PublishedTime,
                LogicFlowJson = d.LogicFlowJson,
                DefinitionJson = d.DefinitionJson,
                Remark = d.Remark
            })
            .FirstAsync()
            ?? throw Oops.Bah("定义不存在");

        return result;
    }

    /// <summary>
    /// 获取流程最新定义
    /// </summary>
    [HttpGet("definitions/latest")]
    public async Task<WorkflowDefinitionOutput> Latest([FromQuery] WorkflowDefinitionLatestInput input)
    {
        if (!input.FlowId.HasValue && string.IsNullOrWhiteSpace(input.FlowCode))
            throw Oops.Bah("请提供 FlowId 或 FlowCode");

        var result = await BuildDefinitionQuery()
            .WhereIF(input.FlowId.HasValue, (d, f) => d.FlowId == input.FlowId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.FlowCode), (d, f) => d.FlowCode == input.FlowCode)
            .Where((d, f) => d.IsLatest == true)
            .Select((d, f) => new WorkflowDefinitionOutput
            {
                Id = d.Id,
                FlowId = d.FlowId,
                FlowCode = d.FlowCode,
                WorkflowCode = d.WorkflowCode,
                FlowName = f.Name,
                Category = f.Category,
                BusinessModule = f.BusinessModule,
                Version = d.Version,
                IsActive = d.IsActive,
                IsLatest = d.IsLatest,
                PublishedTime = d.PublishedTime,
                LogicFlowJson = d.LogicFlowJson,
                DefinitionJson = d.DefinitionJson,
                Remark = d.Remark
            })
            .FirstAsync()
            ?? throw Oops.Bah("尚未发布工作流定义");

        return result;
    }

    /// <summary>
    /// 获取定义简表
    /// </summary>
    [HttpGet("definitions/simple")]
    public async Task<List<WorkflowDefinitionSimpleOutput>> SimpleList([FromQuery] WorkflowDefinitionListInput input)
    {
        return await _definitionRep.AsQueryable()
            .WhereIF(input.FlowId.HasValue, u => u.FlowId == input.FlowId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.FlowCode), u => u.FlowCode == input.FlowCode)
            .WhereIF(input.OnlyLatest == true, u => u.IsLatest == true)
            .OrderBy(u => u.Version, OrderByType.Desc)
            .Select(u => new WorkflowDefinitionSimpleOutput
            {
                Id = u.Id,
                WorkflowCode = u.WorkflowCode,
                Version = u.Version,
                IsLatest = u.IsLatest
            })
            .ToListAsync();
    }

    /// <summary>
    /// 设置定义状态
    /// </summary>
    [HttpPost("definitions/status")]
    public async Task SetDefinitionStatus([FromBody] WorkflowDefinitionStatusInput input)
    {
        var entity = await _definitionRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("定义不存在");
        entity.IsActive = input.IsActive;
        await _definitionRep.AsUpdateable(entity).UpdateColumns(u => new { u.IsActive }).ExecuteCommandAsync();
    }

    /// <summary>
    /// 删除工作流定义
    /// </summary>
    [HttpDelete("definitions")]
    public async Task DeleteDefinition([FromBody] WorkflowDefinitionDeleteInput input)
    {
        var entity = await _definitionRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("定义不存在");
        if (entity.IsActive)
            throw Oops.Bah("请先停用该版本后再删除");

        var flowId = entity.FlowId;
        await _definitionRep.DeleteByIdAsync(input.Id);
        await SyncLatestDefinitionAsync(flowId);
    }

    #region 私有方法

    /// <summary>
    /// 构建定义查询（公共查询逻辑）
    /// </summary>
    private ISugarQueryable<WorkflowDefinition, WorkflowFlow> BuildDefinitionQuery()
    {
        return _definitionRep.AsQueryable()
            .Where(d => d.IsDelete == false)
            .InnerJoin<WorkflowFlow>((d, f) => d.FlowId == f.Id)
            .Where((d, f) => f.IsDelete == false);
    }

    private async Task SyncLatestDefinitionAsync(long flowId)
    {
        var latest = await _definitionRep.AsQueryable()
            .Where(u => u.FlowId == flowId)
            .OrderBy(u => u.Version, OrderByType.Desc)
            .FirstAsync();

        if (latest != null)
        {
            await _definitionRep.AsUpdateable()
                .SetColumns(u => new WorkflowDefinition { IsLatest = false })
                .Where(u => u.FlowId == flowId)
                .ExecuteCommandAsync();

            await _definitionRep.AsUpdateable(new WorkflowDefinition { Id = latest.Id, IsLatest = true })
                .UpdateColumns(u => new { u.IsLatest })
                .ExecuteCommandAsync();

            await _flowRep.AsUpdateable(new WorkflowFlow { Id = flowId, LatestDefinitionId = latest.Id })
                .UpdateColumns(u => new { u.LatestDefinitionId })
                .ExecuteCommandAsync();
        }
        else
        {
            await _flowRep.AsUpdateable(new WorkflowFlow { Id = flowId, LatestDefinitionId = null })
                .UpdateColumns(u => new { u.LatestDefinitionId })
                .ExecuteCommandAsync();
        }
    }

    private static string? BuildRemark(string? baseRemark, List<string> warnings)
    {
        if ((warnings == null || warnings.Count == 0) && string.IsNullOrWhiteSpace(baseRemark))
            return baseRemark;

        var builder = new System.Text.StringBuilder();
        if (!string.IsNullOrWhiteSpace(baseRemark))
            builder.Append(baseRemark.Trim());

        if (warnings != null && warnings.Count > 0)
        {
            if (builder.Length > 0)
                builder.AppendLine();
            builder.Append("[转换提示] ");
            builder.Append(string.Join("；", warnings));
        }

        return builder.ToString();
    }

    #endregion 私有方法
}