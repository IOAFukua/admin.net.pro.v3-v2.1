// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流表单管理
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 20, Description = "工作流表单管理")]
[Route("api/workflow/form")]
public class WorkflowFormService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<WorkflowForm> _formRep;
    private readonly SqlSugarRepository<WorkflowFlow> _flowRep;

    public WorkflowFormService(
        SqlSugarRepository<WorkflowForm> formRep,
        SqlSugarRepository<WorkflowFlow> flowRep)
    {
        _formRep = formRep;
        _flowRep = flowRep;
    }

    /// <summary>
    /// 分页查询表单
    /// </summary>
    [HttpPost("page")]
    public async Task<SqlSugarPagedList<WorkflowFormOutput>> Page([FromBody] WorkflowFormPageInput input)
    {
        var query = _formRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                u => u.Name.Contains(input.Keyword!.Trim()) || u.Code.Contains(input.Keyword!.Trim()))
            .WhereIF(!string.IsNullOrWhiteSpace(input.Category), u => u.Category == input.Category)
            .WhereIF(input.IsPublished.HasValue, u => u.IsPublished == input.IsPublished)
            .WhereIF(input.Status.HasValue, u => u.Status == input.Status);

        return await query
            .OrderBy(u => u.CreateTime, OrderByType.Desc)
            .Select(u => new WorkflowFormOutput
            {
                Id = u.Id,
                Code = u.Code,
                Name = u.Name,
                Category = u.Category,
                Description = u.Description,
                Icon = u.Icon,
                Version = u.Version,
                IsPublished = u.IsPublished,
                PublishedTime = u.PublishedTime,
                Status = u.Status,
                Remark = u.Remark,
                SchemaJson = u.SchemaJson,
                UiSchemaJson = u.UiSchemaJson,
                RuleJson = u.RuleJson,
                CreateTime = u.CreateTime,
                UpdateTime = u.UpdateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 获取表单列表（下拉选择）
    /// </summary>
    [HttpGet("list")]
    public async Task<List<WorkflowFormOptionOutput>> List([FromQuery] WorkflowFormListInput input)
    {
        return await _formRep.AsQueryable()
            .WhereIF(input.IsPublished.HasValue, u => u.IsPublished == input.IsPublished)
            .WhereIF(input.Status.HasValue, u => u.Status == input.Status)
            .OrderBy(u => u.Name)
            .Select(u => new WorkflowFormOptionOutput
            {
                Id = u.Id,
                Code = u.Code,
                Name = u.Name,
                Version = u.Version,
                IsPublished = u.IsPublished
            })
            .ToListAsync();
    }

    /// <summary>
    /// 获取表单详情
    /// </summary>
    [HttpGet("detail")]
    public async Task<WorkflowFormOutput> GetDetail([FromQuery] WorkflowFormDetailInput input)
    {
        var entity = await _formRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("表单不存在");

        return new WorkflowFormOutput
        {
            Id = entity.Id,
            Code = entity.Code,
            Name = entity.Name,
            Category = entity.Category,
            Description = entity.Description,
            Icon = entity.Icon,
            Version = entity.Version,
            IsPublished = entity.IsPublished,
            PublishedTime = entity.PublishedTime,
            Status = entity.Status,
            Remark = entity.Remark,
            SchemaJson = entity.SchemaJson,
            UiSchemaJson = entity.UiSchemaJson,
            RuleJson = entity.RuleJson,
            CreateTime = entity.CreateTime,
            UpdateTime = entity.UpdateTime
        };
    }

    /// <summary>
    /// 新建表单
    /// </summary>
    [HttpPost]
    [UnitOfWork]
    public async Task<long> Add([FromBody] CreateWorkflowFormInput input)
    {
        await ValidateFormNameRepeat(input.Name, null);

        var entity = input.Adapt<WorkflowForm>();
        entity.Code = string.IsNullOrWhiteSpace(entity.Code) ? $"FORM_{DateTime.Now:yyyyMMddHHmmss}" : entity.Code;

        // 检查编码是否重复
        var codeExists = await _formRep.AsQueryable()
            .Where(u => u.Code == entity.Code)
            .AnyAsync();
        if (codeExists)
            throw Oops.Bah("表单编码已存在");

        entity = await _formRep.InsertReturnEntityAsync(entity);
        return entity.Id;
    }

    /// <summary>
    /// 更新表单
    /// </summary>
    [HttpPut]
    [UnitOfWork]
    public async Task Update([FromBody] UpdateWorkflowFormInput input)
    {
        var entity = await _formRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("表单不存在");

        await ValidateFormNameRepeat(input.Name, input.Id);

        // 检查编码是否重复
        if (!string.IsNullOrWhiteSpace(input.Code) && input.Code != entity.Code)
        {
            var codeExists = await _formRep.AsQueryable()
                .Where(u => u.Code == input.Code && u.Id != input.Id)
                .AnyAsync();
            if (codeExists)
                throw Oops.Bah("表单编码已存在");
        }

        input.Adapt(entity);
        await _formRep.AsUpdateable(entity)
            .IgnoreColumns(ignoreAllNullColumns: true, ignoreAllDefaultValue: false)
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 删除表单
    /// </summary>
    [HttpDelete]
    [UnitOfWork]
    public async Task Delete([FromBody] DeleteWorkflowFormInput input)
    {
        var entity = await _formRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("表单不存在");

        // 检查是否被流程绑定
        var bindedFlows = await _flowRep.AsQueryable()
            .Where(u => u.FormId == input.Id)
            .Select(u => u.Name)
            .ToListAsync();

        if (bindedFlows.Any())
        {
            throw Oops.Bah($"表单已被以下流程绑定，无法删除：{string.Join("、", bindedFlows)}");
        }

        await _formRep.DeleteByIdAsync(input.Id);
    }

    /// <summary>
    /// 保存表单设计稿
    /// </summary>
    [HttpPost("design")]
    [UnitOfWork]
    public async Task SaveDesign([FromBody] WorkflowFormDesignInput input)
    {
        var entity = await _formRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("表单不存在");

        if (input.SchemaJson != null)
            entity.SchemaJson = input.SchemaJson;
        if (input.UiSchemaJson != null)
            entity.UiSchemaJson = input.UiSchemaJson;
        if (input.RuleJson != null)
            entity.RuleJson = input.RuleJson;

        await _formRep.AsUpdateable(entity)
            .UpdateColumns(u => new { u.SchemaJson, u.UiSchemaJson, u.RuleJson, u.UpdateTime })
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 发布表单
    /// </summary>
    [HttpPost("publish")]
    [UnitOfWork]
    public async Task Publish([FromBody] PublishWorkflowFormInput input)
    {
        var entity = await _formRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("表单不存在");

        if (string.IsNullOrWhiteSpace(entity.SchemaJson))
            throw Oops.Bah("表单设计稿为空，无法发布");

        // Keep the initial available form at v1; later publishes create the next version.
        if (entity.PublishedTime.HasValue)
            entity.Version += 1;
        entity.IsPublished = true;
        entity.PublishedTime = DateTime.Now;
        if (!string.IsNullOrWhiteSpace(input.Remark))
            entity.Remark = input.Remark;

        await _formRep.AsUpdateable(entity)
            .UpdateColumns(u => new { u.Version, u.IsPublished, u.PublishedTime, u.Remark, u.UpdateTime })
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 取消发布表单
    /// </summary>
    [HttpPost("unpublish")]
    [UnitOfWork]
    public async Task Unpublish([FromBody] BaseIdInput input)
    {
        var entity = await _formRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("表单不存在");

        entity.IsPublished = false;

        await _formRep.AsUpdateable(entity)
            .UpdateColumns(u => new { u.IsPublished, u.UpdateTime })
            .ExecuteCommandAsync();
    }

    /// <summary>
    /// 更新表单状态
    /// </summary>
    [HttpPost("status")]
    [UnitOfWork]
    public async Task SetStatus([FromBody] WorkflowFormStatusInput input)
    {
        var entity = await _formRep.GetByIdAsync(input.Id) ?? throw Oops.Bah("表单不存在");
        entity.Status = input.Status;
        if (!string.IsNullOrWhiteSpace(input.Remark))
            entity.Remark = input.Remark;
        await _formRep.AsUpdateable(entity).UpdateColumns(u => new { u.Status, u.Remark, u.UpdateTime }).ExecuteCommandAsync();
    }

    private async Task ValidateFormNameRepeat(string name, long? excludeId)
    {
        var normalized = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalized)) return;
        var query = _formRep.AsQueryable().Where(u => u.Name == normalized);
        query = query.WhereIF(excludeId.HasValue, u => u.Id != excludeId.Value);
        var exists = await query.AnyAsync();
        if (exists) throw Oops.Bah("已存在相同名称的表单");
    }
}