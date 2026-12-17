// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档命名服务 🧩
/// </summary>
[ApiDescriptionSettings(DocumentConst.GroupName, Order = 900)]
[Route("api/document/naming")]
public class DocumentNamingService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<Document> _documentRep;
    private readonly SqlSugarRepository<DocumentCategory> _categoryRep;

    public DocumentNamingService(
        SqlSugarRepository<Document> documentRep,
        SqlSugarRepository<DocumentCategory> categoryRep)
    {
        _documentRep = documentRep;
        _categoryRep = categoryRep;
    }

    /// <summary>
    /// 生成文档编号 🔖
    /// </summary>
    /// <param name="categoryId">分类ID（可选）</param>
    /// <returns></returns>
    [DisplayName("生成文档编号")]
    [HttpGet("generate-no")]
    public async Task<string> GenerateDocumentNo([FromQuery] long? categoryId = null)
    {
        var options = App.GetConfig<DocumentOptions>("Document");
        var today = DateTime.Today;

        // 如果指定了分类，可以使用分类编码作为前缀的一部分
        string prefix = options.Naming.NumberPrefix;
        if (categoryId.HasValue)
        {
            var category = await _categoryRep.GetByIdAsync(categoryId.Value);
            if (category != null && !string.IsNullOrWhiteSpace(category.Code))
            {
                prefix = $"{prefix}-{category.Code}";
            }
        }

        // 统计今日已生成的文档数
        var count = await _documentRep.AsQueryable()
            .Where(d => d.CreateTime >= today && d.CreateTime < today.AddDays(1))
            .CountAsync();

        var sequenceNo = count + 1;
        return DocumentNamingHelper.GenerateDocumentNo(
            prefix,
            options.Naming.NumberRule,
            sequenceNo);
    }

    /// <summary>
    /// 检查文档名称是否可用 🔖
    /// </summary>
    /// <param name="name">文档名称</param>
    /// <param name="categoryId">分类ID（可选）</param>
    /// <param name="excludeId">排除的文档ID（用于更新时）</param>
    /// <returns></returns>
    [DisplayName("检查文档名称是否可用")]
    [HttpGet("check-name")]
    public async Task<bool> CheckNameAvailable([FromQuery] string name, [FromQuery] long? categoryId = null, [FromQuery] long? excludeId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        var query = _documentRep.AsQueryable()
            .Where(d => d.Name == name.Trim());

        if (categoryId.HasValue)
        {
            query = query.Where(d => d.CategoryId == categoryId);
        }

        if (excludeId.HasValue)
        {
            query = query.Where(d => d.Id != excludeId);
        }

        var exists = await query.AnyAsync();
        return !exists;
    }

    /// <summary>
    /// 处理重名 🔖
    /// </summary>
    /// <param name="name">文档名称</param>
    /// <param name="categoryId">分类ID（可选）</param>
    /// <returns></returns>
    [DisplayName("处理重名")]
    [HttpGet("handle-duplicate")]
    public async Task<string> HandleDuplicateName([FromQuery] string name, [FromQuery] long? categoryId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "未命名文件";

        var normalizedName = DocumentNamingHelper.NormalizeFileName(name);

        // 获取同分类下的所有文档名称
        var query = _documentRep.AsQueryable()
            .Where(d => d.CategoryId == categoryId || (!categoryId.HasValue && d.CategoryId == null))
            .Select(d => d.Name);

        var existingNames = await query.ToListAsync();

        return DocumentNamingHelper.HandleDuplicateName(normalizedName, existingNames);
    }
}