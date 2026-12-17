// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档标签管理服务 🧩
/// </summary>
[ApiDescriptionSettings(DocumentConst.GroupName, Order = 300)]
[Route("api/document/tag")]
public class DocumentTagService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<DocumentTag> _tagRep;
    private readonly SqlSugarRepository<DocumentTagRelation> _tagRelationRep;

    public DocumentTagService(
        SqlSugarRepository<DocumentTag> tagRep,
        SqlSugarRepository<DocumentTagRelation> tagRelationRep)
    {
        _tagRep = tagRep;
        _tagRelationRep = tagRelationRep;
    }

    /// <summary>
    /// 分页查询标签 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("分页查询标签")]
    [HttpPost("page")]
    public async Task<SqlSugarPagedList<DocumentTag>> Page([FromBody] BasePageInput input)
    {
        return await _tagRep.AsQueryable()
            .OrderBy(t => t.UseCount, OrderByType.Desc)
            .OrderBy(t => t.Id, OrderByType.Desc)
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 获取标签列表 🔖
    /// </summary>
    /// <returns></returns>
    [DisplayName("获取标签列表")]
    [HttpGet("list")]
    public async Task<List<DocumentTag>> GetList()
    {
        return await _tagRep.AsQueryable()
            .OrderBy(t => t.UseCount, OrderByType.Desc)
            .OrderBy(t => t.Name, OrderByType.Asc)
            .ToListAsync();
    }

    /// <summary>
    /// 获取热门标签 🔖
    /// </summary>
    /// <param name="count">数量</param>
    /// <returns></returns>
    [DisplayName("获取热门标签")]
    [HttpGet("hot")]
    public async Task<List<DocumentTag>> GetHotTags([FromQuery] int count = 10)
    {
        return await _tagRep.AsQueryable()
            .OrderBy(t => t.UseCount, OrderByType.Desc)
            .Take(count)
            .ToListAsync();
    }

    /// <summary>
    /// 获取标签详情 ℹ️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取标签详情")]
    [HttpGet("detail")]
    public async Task<DocumentTag> Detail([FromQuery] BaseIdInput input)
    {
        return await _tagRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("标签不存在");
    }

    /// <summary>
    /// 新增标签 ➕
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("新增标签")]
    [HttpPost("add")]
    public async Task<long> Add([FromBody] DocumentTag input)
    {
        // 验证名称唯一性
        var exists = await _tagRep.IsAnyAsync(t => t.Name == input.Name);
        if (exists)
            throw Oops.Bah("标签名称已存在");

        await _tagRep.InsertAsync(input);
        return input.Id;
    }

    /// <summary>
    /// 更新标签 ✏️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("更新标签")]
    [HttpPost("update")]
    public async Task Update([FromBody] DocumentTag input)
    {
        var tag = await _tagRep.GetByIdAsync(input.Id);
        if (tag == null)
            throw Oops.Oh("标签不存在");

        // 验证名称唯一性
        if (input.Name != tag.Name)
        {
            var exists = await _tagRep.IsAnyAsync(t => t.Name == input.Name && t.Id != input.Id);
            if (exists)
                throw Oops.Bah("标签名称已存在");
        }

        await _tagRep.UpdateAsync(input);
    }

    /// <summary>
    /// 删除标签 🗑️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("删除标签")]
    [HttpPost("delete")]
    public async Task Delete([FromBody] BaseIdInput input)
    {
        var tag = await _tagRep.GetByIdAsync(input.Id);
        if (tag == null)
            throw Oops.Oh("标签不存在");

        // 删除标签关联
        await _tagRelationRep.DeleteAsync(tr => tr.TagId == input.Id);

        await _tagRep.DeleteAsync(tag);
    }

    /// <summary>
    /// 获取标签推荐 🔖
    /// </summary>
    /// <param name="keyword">关键字</param>
    /// <param name="count">数量</param>
    /// <returns></returns>
    [DisplayName("获取标签推荐")]
    [HttpGet("recommend")]
    public async Task<List<DocumentTag>> GetRecommendTags([FromQuery] string? keyword = null, [FromQuery] int count = 10)
    {
        var query = _tagRep.AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(t => t.Name.Contains(keyword.Trim()));
        }

        return await query
            .OrderBy(t => t.UseCount, OrderByType.Desc)
            .Take(count)
            .ToListAsync();
    }
}