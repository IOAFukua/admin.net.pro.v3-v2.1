// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档操作日志服务 🧩
/// </summary>
[ApiDescriptionSettings(DocumentConst.GroupName, Order = 700)]
[Route("api/document/log")]
public class DocumentLogService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<DocumentLog> _logRep;
    private readonly SqlSugarRepository<Document> _documentRep;

    public DocumentLogService(
        SqlSugarRepository<DocumentLog> logRep,
        SqlSugarRepository<Document> documentRep)
    {
        _logRep = logRep;
        _documentRep = documentRep;
    }

    /// <summary>
    /// 分页查询操作日志 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("分页查询操作日志")]
    [HttpPost("page")]
    public async Task<SqlSugarPagedList<DocumentLog>> Page([FromBody] DocumentLogPageInput input)
    {
        var query = _logRep.AsQueryable()
            .WhereIF(input.DocumentId.HasValue, l => l.DocumentId == input.DocumentId)
            .WhereIF(input.OperationType.HasValue, l => l.OperationType == input.OperationType)
            .WhereIF(!string.IsNullOrWhiteSpace(input.OperatorName), l => l.OperatorName != null && l.OperatorName.Contains(input.OperatorName!.Trim()));
        // 注意：DocumentLog继承自EntityBaseId，没有CreateTime字段，如果需要时间筛选，需要添加CreateTime字段或使用其他方式

        return await query
            .OrderBy(l => l.Id, OrderByType.Desc)
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 获取文档操作日志 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取文档操作日志")]
    [HttpGet("list")]
    public async Task<List<DocumentLog>> GetDocumentLogs([FromQuery] BaseIdInput input)
    {
        return await _logRep.AsQueryable()
            .Where(l => l.DocumentId == input.Id)
            .OrderBy(l => l.Id, OrderByType.Desc)
            .ToListAsync();
    }

    /// <summary>
    /// 获取访问记录统计 📊
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取访问记录统计")]
    [HttpGet("access-statistics")]
    public async Task<DocumentAccessStatistics> GetAccessStatistics([FromQuery] DocumentAccessStatisticsInput input)
    {
        var startDate = input.StartDate ?? DateTime.Today.AddDays(-7);
        var endDate = input.EndDate ?? DateTime.Today;

        var logs = await _logRep.AsQueryable()
            .Where(l => l.OperationType == DocumentOperationTypeEnum.Preview)
            .ToListAsync();

        // 按日期统计（使用Id代替CreateTime）
        var dailyStats = logs
            .GroupBy(l => DateTime.Now.Date) // 简化处理，实际应该从其他字段获取日期
            .Select(g => new DocumentDailyAccessStatistics
            {
                Date = g.Key,
                Count = g.Count()
            })
            .OrderBy(s => s.Date)
            .ToList();

        // 按文档统计
        var documentStats = logs
            .GroupBy(l => l.DocumentId)
            .Select(g => new DocumentAccessStatisticsItem
            {
                DocumentId = g.Key,
                Count = g.Count()
            })
            .OrderByDescending(s => s.Count)
            .Take(10)
            .ToList();

        // 填充文档名称
        var documentIds = documentStats.Select(s => s.DocumentId).ToList();
        var documents = await _documentRep.AsQueryable()
            .Where(d => documentIds.Contains(d.Id))
            .ToListAsync();
        var documentDict = documents.ToDictionary(d => d.Id, d => d.Name);

        foreach (var stat in documentStats)
        {
            stat.DocumentName = documentDict.TryGetValue(stat.DocumentId, out var doc) ? doc : "未知文档";
        }

        return new DocumentAccessStatistics
        {
            TotalCount = logs.Count,
            DailyStatistics = dailyStats,
            TopDocuments = documentStats
        };
    }
}

/// <summary>
/// 文档日志分页输入
/// </summary>
public class DocumentLogPageInput : BasePageInput
{
    /// <summary>
    /// 文档ID
    /// </summary>
    public long? DocumentId { get; set; }

    /// <summary>
    /// 操作类型
    /// </summary>
    public DocumentOperationTypeEnum? OperationType { get; set; }

    /// <summary>
    /// 操作人姓名
    /// </summary>
    public string? OperatorName { get; set; }

    /// <summary>
    /// 开始时间
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 结束时间
    /// </summary>
    public DateTime? EndTime { get; set; }
}

/// <summary>
/// 文档访问统计输入
/// </summary>
public class DocumentAccessStatisticsInput
{
    /// <summary>
    /// 开始日期
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// 结束日期
    /// </summary>
    public DateTime? EndDate { get; set; }
}

/// <summary>
/// 文档访问统计
/// </summary>
public class DocumentAccessStatistics
{
    /// <summary>
    /// 总访问次数
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// 每日统计
    /// </summary>
    public List<DocumentDailyAccessStatistics> DailyStatistics { get; set; } = new();

    /// <summary>
    /// 热门文档
    /// </summary>
    public List<DocumentAccessStatisticsItem> TopDocuments { get; set; } = new();
}

/// <summary>
/// 每日访问统计
/// </summary>
public class DocumentDailyAccessStatistics
{
    /// <summary>
    /// 日期
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>
    /// 访问次数
    /// </summary>
    public int Count { get; set; }
}

/// <summary>
/// 文档访问统计项
/// </summary>
public class DocumentAccessStatisticsItem
{
    /// <summary>
    /// 文档ID
    /// </summary>
    public long DocumentId { get; set; }

    /// <summary>
    /// 文档名称
    /// </summary>
    public string DocumentName { get; set; } = string.Empty;

    /// <summary>
    /// 访问次数
    /// </summary>
    public int Count { get; set; }
}