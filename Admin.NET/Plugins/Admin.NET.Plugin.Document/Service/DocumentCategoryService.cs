// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档分类管理服务 🧩
/// </summary>
[ApiDescriptionSettings(DocumentConst.GroupName, Order = 200)]
[Route("api/document/category")]
public class DocumentCategoryService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<DocumentCategory> _categoryRep;
    private readonly SqlSugarRepository<Document> _documentRep;

    public DocumentCategoryService(
        SqlSugarRepository<DocumentCategory> categoryRep,
        SqlSugarRepository<Document> documentRep)
    {
        _categoryRep = categoryRep;
        _documentRep = documentRep;
    }

    /// <summary>
    /// 获取分类树 🔖
    /// </summary>
    /// <returns></returns>
    [DisplayName("获取分类树")]
    [HttpGet("tree")]
    public async Task<List<DocumentCategoryTreeOutput>> GetTree()
    {
        var categories = await _categoryRep.AsQueryable()
            .OrderBy(c => c.Sort)
            .OrderBy(c => c.CreateTime)
            .ToListAsync();

        return BuildTree(categories, 0);
    }

    /// <summary>
    /// 获取分类列表 🔖
    /// </summary>
    /// <returns></returns>
    [DisplayName("获取分类列表")]
    [HttpGet("list")]
    public async Task<List<DocumentCategory>> GetList()
    {
        return await _categoryRep.AsQueryable()
            .OrderBy(c => c.Sort)
            .OrderBy(c => c.CreateTime)
            .ToListAsync();
    }

    /// <summary>
    /// 获取分类详情 ℹ️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取分类详情")]
    [HttpGet("detail")]
    public async Task<DocumentCategory> Detail([FromQuery] BaseIdInput input)
    {
        return await _categoryRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("分类不存在");
    }

    /// <summary>
    /// 新增分类 ➕
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("新增分类")]
    [HttpPost("add")]
    public async Task<long> Add([FromBody] DocumentCategory input)
    {
        // 验证编码唯一性
        if (!string.IsNullOrWhiteSpace(input.Code))
        {
            var exists = await _categoryRep.IsAnyAsync(c => c.Code == input.Code);
            if (exists)
                throw Oops.Bah("分类编码已存在");
        }

        await _categoryRep.InsertAsync(input);
        return input.Id;
    }

    /// <summary>
    /// 更新分类 ✏️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("更新分类")]
    [HttpPost("update")]
    public async Task Update([FromBody] DocumentCategory input)
    {
        var category = await _categoryRep.GetByIdAsync(input.Id);
        if (category == null)
            throw Oops.Oh("分类不存在");

        // 验证编码唯一性
        if (!string.IsNullOrWhiteSpace(input.Code) && input.Code != category.Code)
        {
            var exists = await _categoryRep.IsAnyAsync(c => c.Code == input.Code && c.Id != input.Id);
            if (exists)
                throw Oops.Bah("分类编码已存在");
        }

        // 验证父级不能是自己
        if (input.ParentId == input.Id)
            throw Oops.Bah("父级分类不能是自己");

        await _categoryRep.UpdateAsync(input);
    }

    /// <summary>
    /// 删除分类 🗑️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("删除分类")]
    [HttpPost("delete")]
    public async Task Delete([FromBody] BaseIdInput input)
    {
        var category = await _categoryRep.GetByIdAsync(input.Id);
        if (category == null)
            throw Oops.Oh("分类不存在");

        // 检查是否有子分类
        var hasChildren = await _categoryRep.IsAnyAsync(c => c.ParentId == input.Id);
        if (hasChildren)
            throw Oops.Bah("存在子分类，无法删除");

        // 检查是否有文档使用此分类
        var hasDocuments = await _documentRep.IsAnyAsync(d => d.CategoryId == input.Id);
        if (hasDocuments)
            throw Oops.Bah("存在文档使用此分类，无法删除");

        await _categoryRep.DeleteAsync(category);
    }

    /// <summary>
    /// 获取分类统计 📊
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取分类统计")]
    [HttpGet("statistics")]
    public async Task<DocumentCategoryStatistics> GetStatistics([FromQuery] BaseIdInput input)
    {
        var category = await _categoryRep.GetByIdAsync(input.Id);
        if (category == null)
            throw Oops.Oh("分类不存在");

        var documents = await _documentRep.AsQueryable()
            .Where(d => d.CategoryId == input.Id && !d.IsDelete)
            .ToListAsync();

        var stats = new
        {
            Count = documents.Count,
            SizeKb = documents.Sum(d => d.SizeKb)
        };

        return new DocumentCategoryStatistics
        {
            CategoryId = category.Id,
            CategoryName = category.Name,
            Count = stats?.Count ?? 0,
            SizeKb = stats?.SizeKb ?? 0
        };
    }

    /// <summary>
    /// 构建分类树
    /// </summary>
    private List<DocumentCategoryTreeOutput> BuildTree(List<DocumentCategory> categories, long parentId)
    {
        return categories
            .Where(c => c.ParentId == parentId)
            .Select(c => new DocumentCategoryTreeOutput
            {
                Id = c.Id,
                ParentId = c.ParentId,
                Name = c.Name,
                Code = c.Code,
                Sort = c.Sort,
                Icon = c.Icon,
                Description = c.Description,
                Color = c.Color,
                Children = BuildTree(categories, c.Id)
            })
            .OrderBy(c => c.Sort)
            .ToList();
    }
}