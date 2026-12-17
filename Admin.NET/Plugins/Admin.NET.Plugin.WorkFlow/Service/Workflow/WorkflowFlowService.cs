// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流流程管理
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 10, Description = "工作流流程管理")]
[Route("api/workflow/flow")]
public class WorkflowFlowService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<WorkflowFlow> _flowRep;
    private readonly SqlSugarRepository<WorkflowDefinition> _definitionRep;
    private readonly SqlSugarRepository<WorkflowForm> _formRep;
    private readonly SqlSugarRepository<WorkflowInstance> _instanceRep;
    private readonly SqlSugarRepository<WorkflowTodo> _todoRep;
    private readonly SqlSugarRepository<WorkflowStepInstance> _stepInstanceRep;
    private readonly SqlSugarRepository<WorkflowExecutionLog> _executionLogRep;
    private readonly SqlSugarRepository<WorkflowFormRecord> _formRecordRep;
    private readonly SqlSugarRepository<WorkflowFlowRecord> _flowRecordRep;
    private readonly ILogger<WorkflowFlowService> _logger;
    private readonly ILogicFlowConverter _logicFlowConverter;

    public WorkflowFlowService(SqlSugarRepository<WorkflowFlow> flowRep,
        SqlSugarRepository<WorkflowDefinition> definitionRep,
        SqlSugarRepository<WorkflowForm> formRep,
        SqlSugarRepository<WorkflowInstance> instanceRep,
        SqlSugarRepository<WorkflowTodo> todoRep,
        SqlSugarRepository<WorkflowStepInstance> stepInstanceRep,
        SqlSugarRepository<WorkflowExecutionLog> executionLogRep,
        SqlSugarRepository<WorkflowFormRecord> formRecordRep,
        SqlSugarRepository<WorkflowFlowRecord> flowRecordRep,
        ILogger<WorkflowFlowService> logger,
        ILogicFlowConverter logicFlowConverter)
    {
        _flowRep = flowRep;
        _definitionRep = definitionRep;
        _formRep = formRep;
        _instanceRep = instanceRep;
        _todoRep = todoRep;
        _stepInstanceRep = stepInstanceRep;
        _executionLogRep = executionLogRep;
        _formRecordRep = formRecordRep;
        _flowRecordRep = flowRecordRep;
        _logger = logger;
        _logicFlowConverter = logicFlowConverter;
    }

    /// <summary>
    /// 分页查询流程
    /// </summary>
    [HttpPost("page")]
    public async Task<SqlSugarPagedList<WorkflowFlowOutput>> Page([FromBody] WorkflowFlowPageInput input)
    {
        var query = _flowRep.AsQueryable()
            .LeftJoin<WorkflowDefinition>((f, d) => f.LatestDefinitionId == d.Id)
            .LeftJoin<WorkflowForm>((f, d, fo) => f.FormId == fo.Id)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                (f, d, fo) => f.Name.Contains(input.Keyword!.Trim()) || f.Code.Contains(input.Keyword!.Trim()))
            .WhereIF(!string.IsNullOrWhiteSpace(input.Category), (f, d, fo) => f.Category == input.Category)
            .WhereIF(input.Status.HasValue, (f, d, fo) => f.Status == input.Status);

        return await query
            .OrderBy((f, d, fo) => f.CreateTime, OrderByType.Desc)
            .Select((f, d, fo) => new WorkflowFlowOutput
            {
                Id = f.Id,
                Code = f.Code,
                Name = f.Name,
                Category = f.Category,
                Icon = f.Icon,
                FormId = f.FormId,
                FormCode = f.FormCode,
                FormName = fo.Name,
                FormType = f.FormType,
                BusinessModule = f.BusinessModule,
                FormVersion = fo.Version,
                IsFormPublished = fo.IsPublished,
                FlowJson = f.FlowJson,
                Status = f.Status,
                Remark = f.Remark,
                LatestDefinitionId = f.LatestDefinitionId,
                LatestVersion = d.Version,
                LatestPublishedTime = d.PublishedTime,
                CreateTime = f.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 获取流程列表
    /// </summary>
    [HttpGet("list")]
    public async Task<List<WorkflowFlowOptionOutput>> List([FromQuery] WorkflowFlowListInput input)
    {
        return await _flowRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Category), u => u.Category == input.Category)
            .WhereIF(input.Status.HasValue, u => u.Status == input.Status)
            .OrderBy(u => u.Name)
            .Select(u => new WorkflowFlowOptionOutput
            {
                Id = u.Id,
                Code = u.Code,
                Name = u.Name,
                Category = u.Category
            })
            .ToListAsync();
    }

    /// <summary>
    /// 获取流程详情
    /// </summary>
    [HttpGet("detail")]
    public async Task<WorkflowFlowOutput> Detail([FromQuery] WorkflowFlowDetailInput input)
    {
        var entity = await _flowRep.AsQueryable()
            .Where(f => f.IsDelete == false)
            .LeftJoin<WorkflowDefinition>((f, d) => f.LatestDefinitionId == d.Id)
            .LeftJoin<WorkflowForm>((f, d, fo) => f.FormId == fo.Id && fo.IsDelete == false)
            .Where((f, d, fo) => f.Id == input.Id)
            .Select((f, d, fo) => new WorkflowFlowOutput
            {
                Id = f.Id,
                Code = f.Code,
                Name = f.Name,
                Category = f.Category,
                Icon = f.Icon,
                FormId = f.FormId,
                FormCode = f.FormCode,
                FormName = fo.Name,
                FormType = f.FormType,
                BusinessModule = f.BusinessModule,
                FormVersion = fo.Version,
                IsFormPublished = fo.IsPublished,
                FormJson = f.FormJson,
                FlowJson = f.FlowJson,
                Status = f.Status,
                Remark = f.Remark,
                LatestDefinitionId = f.LatestDefinitionId,
                LatestVersion = d.Version,
                CreateTime = f.CreateTime
            })
            .FirstAsync();

        if (entity == null)
            throw Oops.Bah("流程不存在");

        return entity;
    }

    /// <summary>
    /// 新建流程
    /// </summary>
    [HttpPost]
    public async Task<long> Add([FromBody] CreateWorkflowFlowInput input)
    {
        await ValidateFlowNameRepeat(input.Name, null);

        var entity = input.Adapt<WorkflowFlow>();
        entity.Name = entity.Name?.Trim();
        entity.Code = string.IsNullOrWhiteSpace(entity.Code)
            ? $"FLOW_{DateTime.Now:yyyyMMddHHmmssfff}"
            : entity.Code?.Trim();

        await FillFormInfo(entity);

        await _flowRep.InsertAsync(entity);
        return entity.Id;
    }

    /// <summary>
    /// 更新流程
    /// </summary>
    [HttpPut]
    public async Task Update([FromBody] UpdateWorkflowFlowInput input)
    {
        await ValidateFlowNameRepeat(input.Name, input.Id);
        var entity = await _flowRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("流程不存在");

        input.Adapt(entity);
        entity.Name = entity.Name?.Trim();
        entity.Code = string.IsNullOrWhiteSpace(entity.Code)
            ? entity.Code
            : entity.Code.Trim();

        await FillFormInfo(entity);

        await _flowRep.AsUpdateable(entity)
            .IgnoreColumns(ignoreAllNullColumns: true, ignoreAllDefaultValue: false)
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 删除流程
    /// </summary>
    [HttpDelete]
    [UnitOfWork]
    public async Task Delete([FromBody] DeleteWorkflowFlowInput input)
    {
        var entity = await _flowRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("流程不存在");

        // 检查是否有发布记录
        var definitions = await _definitionRep.GetListAsync(u => u.FlowId == entity.Id && u.IsDelete == false);
        if (definitions.Any())
        {
            if (!input.ForceDelete)
            {
                throw Oops.Bah($"流程已存在 {definitions.Count} 个发布版本，无法删除。请先删除所有版本，或使用强制删除选项。");
            }

            // 强制删除：先删除所有定义（包括激活的）
            _logger.LogWarning("强制删除流程，删除 {DefinitionCount} 个流程定义 - FlowId: {FlowId}", definitions.Count, entity.Id);
            foreach (var def in definitions)
            {
                await _definitionRep.DeleteByIdAsync(def.Id);
                _logger.LogInformation("已删除流程定义 - Id: {DefinitionId}, Version: {Version}", def.Id, def.Version);
            }
        }

        // 级联删除：先删除所有关联的流程实例及其相关数据
        var instances = await _instanceRep.AsQueryable()
            .Where(u => u.FlowId == entity.Id)
            .Select(u => u.InstanceCode)
            .ToListAsync();

        if (instances.Any())
        {
            // 删除执行日志
            await _executionLogRep.AsDeleteable()
                .Where(u => instances.Contains(u.InstanceCode))
                .ExecuteCommandAsync();

            // 删除表单记录
            await _formRecordRep.AsDeleteable()
                .Where(u => instances.Contains(u.InstanceCode))
                .ExecuteCommandAsync();

            // 删除流程记录
            await _flowRecordRep.AsDeleteable()
                .Where(u => instances.Contains(u.InstanceCode))
                .ExecuteCommandAsync();

            // 删除待办任务
            await _todoRep.AsDeleteable()
                .Where(u => instances.Contains(u.InstanceCode))
                .ExecuteCommandAsync();

            // 删除步骤实例
            await _stepInstanceRep.AsDeleteable()
                .Where(u => instances.Contains(u.InstanceCode))
                .ExecuteCommandAsync();

            // 删除流程实例
            await _instanceRep.AsDeleteable()
                .Where(u => u.FlowId == entity.Id)
                .ExecuteCommandAsync();
        }

        // 最后删除流程本身
        await _flowRep.DeleteByIdAsync(input.Id);
    }

    /// <summary>
    /// 保存设计稿
    /// </summary>
    [HttpPost("design")]
    public async Task SaveDesign([FromBody] WorkflowFlowDesignInput input)
    {
        var entity = await _flowRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("流程不存在");

        if (input.FormJson != null)
            entity.FormJson = input.FormJson;
        if (input.FlowJson != null)
            entity.FlowJson = input.FlowJson;
        if (input.FormId.HasValue)
            entity.FormId = input.FormId;
        if (!string.IsNullOrWhiteSpace(input.FormCode))
            entity.FormCode = input.FormCode;

        // 验证流程定义是否完整
        var logicFlowConvertResult = _logicFlowConverter.Convert(input.FlowJson, new WorkflowDslMetadata());
        if (logicFlowConvertResult.Definition?.Warnings.Count > 0)
            throw Oops.Bah(logicFlowConvertResult.Definition.Warnings.ToJson());

        await FillFormInfo(entity);
        await _flowRep.AsUpdateable(entity)
            .IgnoreColumns(ignoreAllNullColumns: true, ignoreAllDefaultValue: false)
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 更新流程状态
    /// </summary>
    [HttpPost("status")]
    public async Task SetStatus([FromBody] WorkflowFlowStatusInput input)
    {
        var entity = await _flowRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("流程不存在");
        entity.Status = input.Status;
        entity.Remark = input.Remark ?? entity.Remark;
        await _flowRep.AsUpdateable(entity).UpdateColumns(u => new { u.Status, u.Remark }).ExecuteCommandAsync();
    }

    private async Task ValidateFlowNameRepeat(string name, long? excludeId)
    {
        var normalized = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalized)) return;
        var query = _flowRep.AsQueryable().Where(u => u.Name == normalized);
        query = query.WhereIF(excludeId.HasValue, u => u.Id != excludeId.Value);
        var exists = await query.AnyAsync();
        if (exists) throw Oops.Bah("已存在相同名称的流程");
    }

    private async Task FillFormInfo(WorkflowFlow entity)
    {
        if (entity.FormId.HasValue)
        {
            var form = await _formRep.GetByIdAsync(entity.FormId.Value);
            if (form != null)
            {
                entity.FormCode = string.IsNullOrWhiteSpace(form.Code) ? form.Id.ToString() : form.Code;
                entity.FormJson = form.SchemaJson;
            }
        }
        else
        {
            entity.FormCode = null;
            entity.FormJson = null;
        }
    }
}