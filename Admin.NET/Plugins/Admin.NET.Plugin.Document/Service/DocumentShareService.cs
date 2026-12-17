// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档分享管理服务 🧩
/// </summary>
[ApiDescriptionSettings(DocumentConst.GroupName, Order = 600)]
[Route("api/document/share")]
public class DocumentShareService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<DocumentShare> _shareRep;
    private readonly SqlSugarRepository<Document> _documentRep;
    private readonly SqlSugarRepository<SysFile> _sysFileRep;
    private readonly UserManager _userManager;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public DocumentShareService(
        SqlSugarRepository<DocumentShare> shareRep,
        SqlSugarRepository<Document> documentRep,
        SqlSugarRepository<SysFile> sysFileRep,
        UserManager userManager,
        IHttpContextAccessor httpContextAccessor)
    {
        _shareRep = shareRep;
        _documentRep = documentRep;
        _sysFileRep = sysFileRep;
        _userManager = userManager;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// 生成分享链接 ➕
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("生成分享链接")]
    [HttpPost("create")]
    public async Task<DocumentShareOutput> CreateShare([FromBody] DocumentShareInput input)
    {
        var document = await _documentRep.GetByIdAsync(input.DocumentId);
        if (document == null)
            throw Oops.Oh("文档不存在");

        // 生成分享码
        var shareCode = GenerateShareCode();

        // 计算过期时间
        DateTime? expireTime = null;
        if (input.ValidDays > 0)
        {
            expireTime = DateTime.Now.AddDays(input.ValidDays);
        }

        var share = new DocumentShare
        {
            DocumentId = input.DocumentId,
            ShareCode = shareCode,
            Password = input.Password,
            ValidDays = input.ValidDays,
            ExpireTime = expireTime,
            SharePermission = input.SharePermission,
            IsEnabled = true
        };

        await _shareRep.InsertAsync(share);

        return new DocumentShareOutput
        {
            Id = share.Id,
            DocumentId = share.DocumentId,
            ShareCode = share.ShareCode,
            ShareUrl = GenerateShareUrl(share.ShareCode),
            HasPassword = !string.IsNullOrWhiteSpace(share.Password),
            ValidDays = share.ValidDays,
            ExpireTime = share.ExpireTime,
            AccessCount = share.AccessCount,
            SharePermission = share.SharePermission,
            IsEnabled = share.IsEnabled,
            CreateTime = DateTime.Now // DocumentShare继承自EntityBaseId，没有CreateTime
        };
    }

    /// <summary>
    /// 验证分享链接 🔖
    /// </summary>
    /// <param name="input">验证分享输入（包含分享码和密码）</param>
    /// <returns></returns>
    [DisplayName("验证分享链接")]
    [HttpPost("verify")]
    [AllowAnonymous]
    public async Task<DocumentShareOutput> VerifyShare([FromBody] VerifyShareInput input)
    {
        var share = await _shareRep.GetFirstAsync(s => s.ShareCode == input.ShareCode && s.IsEnabled);
        if (share == null)
            throw Oops.Oh("分享链接不存在或已失效");

        // 检查是否过期
        if (share.ExpireTime.HasValue && share.ExpireTime.Value < DateTime.Now)
            throw Oops.Bah("分享链接已过期");

        // 验证密码
        if (!string.IsNullOrWhiteSpace(share.Password))
        {
            if (string.IsNullOrWhiteSpace(input.Password) || share.Password != input.Password)
                throw Oops.Bah("分享密码错误");
        }

        // 更新访问次数
        share.AccessCount++;
        await _shareRep.UpdateAsync(share);

        return new DocumentShareOutput
        {
            Id = share.Id,
            DocumentId = share.DocumentId,
            ShareCode = share.ShareCode,
            ShareUrl = GenerateShareUrl(share.ShareCode),
            HasPassword = !string.IsNullOrWhiteSpace(share.Password),
            ValidDays = share.ValidDays,
            ExpireTime = share.ExpireTime,
            AccessCount = share.AccessCount,
            SharePermission = share.SharePermission,
            IsEnabled = share.IsEnabled,
            CreateTime = DateTime.Now // DocumentShare继承自EntityBaseId，没有CreateTime
        };
    }

    /// <summary>
    /// 批量生成分享链接 ➕
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("批量生成分享链接")]
    [HttpPost("batch-create")]
    public async Task<List<DocumentShareOutput>> BatchCreateShare([FromBody] BatchShareInput input)
    {
        if (input.DocumentIds == null || input.DocumentIds.Count == 0)
            throw Oops.Oh("请选择要分享的文档");

        var userId = _userManager.UserId;
        var result = new List<DocumentShareOutput>();
        var notFoundDocuments = new List<long>();
        var noPermissionDocuments = new List<long>();

        foreach (var documentId in input.DocumentIds)
        {
            var document = await _documentRep.GetByIdAsync(documentId);
            if (document == null)
            {
                notFoundDocuments.Add(documentId);
                continue;
            }

            // 检查权限：只有文档创建者才能分享
            if (document.CreateUserId != userId)
            {
                noPermissionDocuments.Add(documentId);
                continue;
            }

            // 检查是否已存在分享链接
            var existingShare = await _shareRep.GetFirstAsync(s => s.DocumentId == documentId && s.IsEnabled);
            if (existingShare != null)
            {
                result.Add(new DocumentShareOutput
                {
                    Id = existingShare.Id,
                    DocumentId = existingShare.DocumentId,
                    ShareCode = existingShare.ShareCode,
                    ShareUrl = GenerateShareUrl(existingShare.ShareCode),
                    HasPassword = !string.IsNullOrWhiteSpace(existingShare.Password),
                    ValidDays = existingShare.ValidDays,
                    ExpireTime = existingShare.ExpireTime,
                    AccessCount = existingShare.AccessCount,
                    SharePermission = existingShare.SharePermission,
                    IsEnabled = existingShare.IsEnabled,
                    CreateTime = DateTime.Now
                });
                continue;
            }

            // 生成分享码
            var shareCode = GenerateShareCode();

            // 计算过期时间
            DateTime? expireTime = null;
            if (input.ValidDays > 0)
            {
                expireTime = DateTime.Now.AddDays(input.ValidDays);
            }

            var share = new DocumentShare
            {
                DocumentId = documentId,
                ShareCode = shareCode,
                Password = input.Password,
                ValidDays = input.ValidDays,
                ExpireTime = expireTime,
                SharePermission = input.SharePermission,
                IsEnabled = true
            };

            await _shareRep.InsertAsync(share);

            result.Add(new DocumentShareOutput
            {
                Id = share.Id,
                DocumentId = share.DocumentId,
                ShareCode = share.ShareCode,
                ShareUrl = GenerateShareUrl(share.ShareCode),
                HasPassword = !string.IsNullOrWhiteSpace(share.Password),
                ValidDays = share.ValidDays,
                ExpireTime = share.ExpireTime,
                AccessCount = share.AccessCount,
                SharePermission = share.SharePermission,
                IsEnabled = share.IsEnabled,
                CreateTime = DateTime.Now
            });
        }

        // 如果有部分文档处理失败，抛出异常告知用户
        if (notFoundDocuments.Count > 0 || noPermissionDocuments.Count > 0)
        {
            var errorMsg = "";
            if (notFoundDocuments.Count > 0)
                errorMsg += $"文档ID {string.Join(", ", notFoundDocuments)} 不存在；";
            if (noPermissionDocuments.Count > 0)
                errorMsg += $"文档ID {string.Join(", ", noPermissionDocuments)} 无权限分享；";

            if (result.Count == 0)
                throw Oops.Oh(errorMsg.TrimEnd('；'));
            // 如果部分成功，不抛异常，只记录日志
        }

        if (result.Count == 0)
            throw Oops.Oh("未能生成任何分享链接，请检查文档是否存在或您是否有权限");

        return result;
    }

    /// <summary>
    /// 通过分享码获取文档信息 🔖
    /// </summary>
    /// <param name="shareCode">分享码</param>
    /// <param name="password">密码（如果分享需要密码）</param>
    /// <returns></returns>
    [DisplayName("通过分享码获取文档信息")]
    [HttpGet("document-by-code")]
    [AllowAnonymous]
    public async Task<DocumentDetailOutput> GetDocumentByShareCode([FromQuery] string shareCode, [FromQuery] string? password = null)
    {
        var share = await _shareRep.GetFirstAsync(s => s.ShareCode == shareCode && s.IsEnabled);
        if (share == null)
            throw Oops.Oh("分享链接不存在或已失效");

        // 检查是否过期
        if (share.ExpireTime.HasValue && share.ExpireTime.Value < DateTime.Now)
            throw Oops.Bah("分享链接已过期");

        // 如果设置了密码，必须提供正确的密码才能获取文档信息
        if (!string.IsNullOrWhiteSpace(share.Password))
        {
            if (string.IsNullOrWhiteSpace(password) || share.Password != password)
                throw Oops.Bah("分享密码错误或未提供密码");
        }

        var document = await _documentRep.GetByIdAsync(share.DocumentId);
        if (document == null)
            throw Oops.Oh("文档不存在");

        // 获取文件信息，用于预览（无论权限如何，都需要返回文件URL用于预览）
        var sysFile = await _sysFileRep.GetByIdAsync(document.FileId);
        var fileUrl = sysFile?.Url;

        // 这里需要返回文档详情，但需要简化处理，避免暴露敏感信息
        // 对于分享链接，无论是"仅查看"还是"可下载"，都需要返回 FileUrl 用于预览
        // 区别在于："仅查看"不能下载，"可下载"可以下载
        return new DocumentDetailOutput
        {
            Id = document.Id,
            DocumentNo = document.DocumentNo,
            Name = document.Name,
            DocumentType = document.DocumentType,
            SizeInfo = FileSizeHelper.FormatFileSize(document.SizeKb),
            Thumbnail = document.Thumbnail ?? fileUrl, // 如果没有缩略图，使用文件URL
            Description = document.Description,
            Status = document.Status,
            CreateTime = document.CreateTime,
            FileUrl = DocumentUrlHelper.ResolveFileUrl(fileUrl) // 返回文件URL，用于预览
        };
    }

    /// <summary>
    /// 获取分享信息 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取分享信息")]
    [HttpGet("detail")]
    public async Task<DocumentShareOutput> GetShareDetail([FromQuery] BaseIdInput input)
    {
        var share = await _shareRep.GetByIdAsync(input.Id);
        if (share == null)
            throw Oops.Oh("分享信息不存在");

        return new DocumentShareOutput
        {
            Id = share.Id,
            DocumentId = share.DocumentId,
            ShareCode = share.ShareCode,
            ShareUrl = GenerateShareUrl(share.ShareCode),
            HasPassword = !string.IsNullOrWhiteSpace(share.Password),
            ValidDays = share.ValidDays,
            ExpireTime = share.ExpireTime,
            AccessCount = share.AccessCount,
            SharePermission = share.SharePermission,
            IsEnabled = share.IsEnabled,
            CreateTime = DateTime.Now // DocumentShare继承自EntityBaseId，没有CreateTime
        };
    }

    /// <summary>
    /// 取消分享 🗑️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("取消分享")]
    [HttpPost("cancel")]
    public async Task CancelShare([FromBody] BaseIdInput input)
    {
        var share = await _shareRep.GetByIdAsync(input.Id);
        if (share == null)
            throw Oops.Oh("分享信息不存在");

        // 检查权限：只有文档创建者才能取消分享
        var document = await _documentRep.GetByIdAsync(share.DocumentId);
        if (document == null)
            throw Oops.Oh("文档不存在");

        if (document.CreateUserId != _userManager.UserId)
            throw Oops.Oh("您没有权限取消此分享");

        share.IsEnabled = false;
        await _shareRep.UpdateAsync(share);
    }

    /// <summary>
    /// 删除分享 🗑️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("删除分享")]
    [HttpPost("delete")]
    public async Task DeleteShare([FromBody] BaseIdInput input)
    {
        var share = await _shareRep.GetByIdAsync(input.Id);
        if (share == null)
            throw Oops.Oh("分享信息不存在");

        // 检查权限：只有文档创建者才能删除分享
        var document = await _documentRep.GetByIdAsync(share.DocumentId);
        if (document == null)
            throw Oops.Oh("文档不存在");

        if (document.CreateUserId != _userManager.UserId)
            throw Oops.Oh("您没有权限删除此分享");

        await _shareRep.DeleteByIdAsync(input.Id);
    }

    /// <summary>
    /// 获取我的分享列表 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取我的分享列表")]
    [HttpPost("my")]
    public async Task<SqlSugarPagedList<DocumentShareOutput>> GetMyShares([FromBody] BasePageInput input)
    {
        var pagedList = await _shareRep.AsQueryable()
            .InnerJoin<Document>((s, d) => s.DocumentId == d.Id)
            .LeftJoin<DocumentCategory>((s, d, c) => d.CategoryId == c.Id)
            .ClearFilter<Document>()
            .Where((s, d, c) => !d.IsDelete && d.CreateUserId == _userManager.UserId)
            .OrderBy((s, d, c) => s.Id, OrderByType.Desc)
            .Select((s, d, c) => new DocumentShareOutput
            {
                Id = s.Id,
                DocumentId = s.DocumentId,
                DocumentName = d.Name,
                DocumentNo = d.DocumentNo,
                CategoryName = c.Name,
                ShareUserName = d.CreateUserName,
                ShareCode = s.ShareCode,
                ShareUrl = string.Empty,
                HasPassword = !string.IsNullOrWhiteSpace(s.Password),
                ValidDays = s.ValidDays,
                ExpireTime = s.ExpireTime,
                AccessCount = s.AccessCount,
                SharePermission = s.SharePermission,
                IsEnabled = s.IsEnabled,
                CreateTime = DateTime.Now
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 在查询结果后生成分享URL
        foreach (var item in pagedList.Items)
        {
            item.ShareUrl = GenerateShareUrl(item.ShareCode);
        }

        return pagedList;
    }

    /// <summary>
    /// 生成分享码
    /// </summary>
    private string GenerateShareCode()
    {
        return Guid.NewGuid().ToString("N")[..16].ToUpper();
    }

    /// <summary>
    /// 生成分享URL（返回相对路径，由前端根据当前页面URL生成完整URL）
    /// </summary>
    private string GenerateShareUrl(string shareCode)
    {
        // 返回路由路径，由前端拼接 origin + #（避免 /#/document/... 被二次拼接导致路径重复）
        return $"/document/share/{shareCode}";
    }
}

/// <summary>
/// 验证分享输入
/// </summary>
public class VerifyShareInput
{
    /// <summary>
    /// 分享码
    /// </summary>
    [Required(ErrorMessage = "分享码不能为空")]
    public string ShareCode { get; set; } = string.Empty;

    /// <summary>
    /// 密码
    /// </summary>
    public string? Password { get; set; }
}

/// <summary>
/// 批量分享输入
/// </summary>
public class BatchShareInput
{
    /// <summary>
    /// 文档ID列表
    /// </summary>
    [Required(ErrorMessage = "文档ID列表不能为空")]
    public List<long> DocumentIds { get; set; } = new();

    /// <summary>
    /// 分享密码
    /// </summary>
    [MaxLength(64, ErrorMessage = "分享密码长度不能超过64")]
    public string? Password { get; set; }

    /// <summary>
    /// 有效期（天，0表示永久）
    /// </summary>
    public int ValidDays { get; set; } = 0;

    /// <summary>
    /// 分享权限（1-查看，2-下载）
    /// </summary>
    public int SharePermission { get; set; } = 1;
}