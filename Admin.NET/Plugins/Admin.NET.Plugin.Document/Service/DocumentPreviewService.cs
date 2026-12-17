// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档预览服务 🧩
/// </summary>
[ApiDescriptionSettings(DocumentConst.GroupName, Order = 800)]
[Route("api/document/preview")]
public class DocumentPreviewService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<Document> _documentRep;
    private readonly SqlSugarRepository<SysFile> _sysFileRep;
    private readonly SqlSugarRepository<DocumentLog> _logRep;
    private readonly SqlSugarRepository<DocumentPermission> _permissionRep;
    private readonly SysUserRoleService _sysUserRoleService;
    private readonly UserManager _userManager;

    public DocumentPreviewService(
        SqlSugarRepository<Document> documentRep,
        SqlSugarRepository<SysFile> sysFileRep,
        SqlSugarRepository<DocumentLog> logRep,
        SqlSugarRepository<DocumentPermission> permissionRep,
        SysUserRoleService sysUserRoleService,
        UserManager userManager)
    {
        _documentRep = documentRep;
        _sysFileRep = sysFileRep;
        _logRep = logRep;
        _permissionRep = permissionRep;
        _sysUserRoleService = sysUserRoleService;
        _userManager = userManager;
    }

    /// <summary>
    /// 获取预览URL 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取预览URL")]
    [HttpGet("url")]
    public async Task<DocumentPreviewOutput> GetPreviewUrl([FromQuery] BaseIdInput input)
    {
        var document = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .FirstAsync(d => d.Id == input.Id && !d.IsDelete);
        if (document == null)
            throw Oops.Oh("文档不存在");

        await EnsureCanPreview(document);

        var sysFile = await _sysFileRep.GetByIdAsync(document.FileId);
        if (sysFile == null)
            throw Oops.Oh("文件不存在");

        // 更新访问记录
        document.LastAccessTime = DateTime.Now;
        document.AccessCount++;
        await _documentRep.UpdateAsync(document);

        // 记录操作日志
        var log = new DocumentLog
        {
            DocumentId = document.Id,
            OperationType = DocumentOperationTypeEnum.Preview,
            OperatorId = _userManager.UserId,
            OperatorName = _userManager.RealName,
            IpAddress = App.HttpContext?.GetRemoteIpAddressToIPv4(),
            Description = "预览文档"
        };
        await _logRep.InsertAsync(log);

        // 判断预览方式
        var previewType = GetPreviewType(document.DocumentType);
        var previewComponent = FileTypeHelper.GetPreviewComponentName(document.DocumentType);

        return new DocumentPreviewOutput
        {
            DocumentId = document.Id,
            FileUrl = DocumentUrlHelper.ResolveFileUrl(sysFile.Url),
            PreviewType = previewType,
            PreviewComponent = previewComponent,
            DocumentType = document.DocumentType
        };
    }

    /// <summary>
    /// 检查预览权限
    /// </summary>
    private async Task EnsureCanPreview(Document document)
    {
        var userId = _userManager.UserId;
        if (document.CreateUserId == userId)
            return;

        var hasExplicitPermissions = await _permissionRep.IsAnyAsync(p => p.DocumentId == document.Id);
        if (!hasExplicitPermissions)
            return;

        var userRoleIds = await _sysUserRoleService.GetUserRoleIdList(userId);
        var hasViewPermission = await _permissionRep.IsAnyAsync(p =>
            p.DocumentId == document.Id &&
            p.PermissionType == DocumentPermissionTypeEnum.View &&
            ((p.ObjectType == 1 && p.ObjectId == userId) ||
             (p.ObjectType == 2 && p.ObjectId == _userManager.OrgId) ||
             (p.ObjectType == 3 && userRoleIds.Contains(p.ObjectId))));

        if (!hasViewPermission)
            throw Oops.Oh("您没有权限预览该文档");
    }

    /// <summary>
    /// 获取预览类型
    /// </summary>
    private string GetPreviewType(DocumentTypeEnum documentType)
    {
        return documentType switch
        {
            DocumentTypeEnum.Word or DocumentTypeEnum.Excel or DocumentTypeEnum.Pdf => "vue-office",
            DocumentTypeEnum.Image => "image",
            DocumentTypeEnum.Txt => "text",
            DocumentTypeEnum.Video or DocumentTypeEnum.Audio => "media",
            _ => "iframe"
        };
    }
}

/// <summary>
/// 文档预览输出
/// </summary>
public class DocumentPreviewOutput
{
    /// <summary>
    /// 文档ID
    /// </summary>
    public long DocumentId { get; set; }

    /// <summary>
    /// 文件URL
    /// </summary>
    public string? FileUrl { get; set; }

    /// <summary>
    /// 预览类型
    /// </summary>
    public string PreviewType { get; set; } = string.Empty;

    /// <summary>
    /// 预览组件名称
    /// </summary>
    public string PreviewComponent { get; set; } = string.Empty;

    /// <summary>
    /// 文档类型
    /// </summary>
    public DocumentTypeEnum DocumentType { get; set; }
}