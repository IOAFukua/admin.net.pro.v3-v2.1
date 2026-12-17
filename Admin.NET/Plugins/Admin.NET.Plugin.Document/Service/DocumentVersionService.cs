// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档版本管理服务 🧩
/// </summary>
[ApiDescriptionSettings(DocumentConst.GroupName, Order = 500)]
[Route("api/document/version")]
public class DocumentVersionService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<DocumentVersion> _versionRep;
    private readonly SqlSugarRepository<Document> _documentRep;
    private readonly SqlSugarRepository<SysFile> _sysFileRep;
    private readonly SysFileService _sysFileService;
    private readonly UserManager _userManager;

    public DocumentVersionService(
        SqlSugarRepository<DocumentVersion> versionRep,
        SqlSugarRepository<Document> documentRep,
        SqlSugarRepository<SysFile> sysFileRep,
        SysFileService sysFileService,
        UserManager userManager)
    {
        _versionRep = versionRep;
        _documentRep = documentRep;
        _sysFileRep = sysFileRep;
        _sysFileService = sysFileService;
        _userManager = userManager;
    }

    /// <summary>
    /// 获取文档版本列表 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取文档版本列表")]
    [HttpGet("list")]
    public async Task<List<DocumentVersionOutput>> GetVersionList([FromQuery] BaseIdInput input)
    {
        var versions = await _versionRep.AsQueryable()
            .Where(v => v.DocumentId == input.Id)
            .OrderBy(v => v.Id, OrderByType.Desc)
            .ToListAsync();

        var fileIds = versions.Select(v => v.FileId).Distinct().ToList();
        var files = await _sysFileRep.AsQueryable()
            .Where(f => fileIds.Contains(f.Id))
            .ToListAsync();
        var fileDict = files.ToDictionary(f => f.Id, f => f);

        return versions.Select(v => new DocumentVersionOutput
        {
            Id = v.Id,
            Version = v.Version,
            FileId = v.FileId,
            FileUrl = fileDict.TryGetValue(v.FileId, out var f) ? f.Url : null,
            ChangeDescription = v.ChangeDescription,
            CreateTime = DateTime.Now, // DocumentVersion继承自EntityBaseId，没有CreateTime字段
            CreateUserName = null // DocumentVersion继承自EntityBaseId，没有CreateUserName字段
        }).ToList();
    }

    /// <summary>
    /// 创建新版本 ➕
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("创建新版本")]
    [HttpPost("create")]
    public async Task<long> CreateVersion([FromBody] CreateVersionInput input)
    {
        var document = await _documentRep.GetByIdAsync(input.DocumentId);
        if (document == null)
            throw Oops.Oh("文档不存在");

        // 上传新文件
        if (input.File != null)
        {
            var uploadInput = new UploadFileInput { File = input.File };
            var sysFile = await _sysFileService.UploadFile(uploadInput);

            // 获取当前最大版本号
            var maxVersion = await _versionRep.AsQueryable()
                .Where(v => v.DocumentId == input.DocumentId)
                .OrderBy(v => v.Id, OrderByType.Desc)
                .Select(v => v.Version)
                .FirstAsync();

            var newVersion = IncrementVersion(maxVersion ?? "1.0");

            var version = new DocumentVersion
            {
                DocumentId = input.DocumentId,
                Version = newVersion,
                FileId = sysFile.Id,
                ChangeDescription = input.ChangeDescription
            };

            await _versionRep.InsertAsync(version);

            // 更新文档的文件ID和版本号
            document.FileId = sysFile.Id;
            document.Version = newVersion;
            await _documentRep.UpdateAsync(document);

            return version.Id;
        }

        throw Oops.Bah("文件不能为空");
    }

    /// <summary>
    /// 版本回退 🔄
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("版本回退")]
    [HttpPost("rollback")]
    public async Task Rollback([FromBody] RollbackVersionInput input)
    {
        var version = await _versionRep.GetByIdAsync(input.VersionId);
        if (version == null)
            throw Oops.Oh("版本不存在");

        var document = await _documentRep.GetByIdAsync(version.DocumentId);
        if (document == null)
            throw Oops.Oh("文档不存在");

        // 回退到指定版本
        document.FileId = version.FileId;
        document.Version = version.Version;
        await _documentRep.UpdateAsync(document);
    }

    /// <summary>
    /// 删除版本 🗑️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("删除版本")]
    [HttpPost("delete")]
    public async Task DeleteVersion([FromBody] BaseIdInput input)
    {
        var version = await _versionRep.GetByIdAsync(input.Id);
        if (version == null)
            throw Oops.Oh("版本不存在");

        // 检查是否是当前版本
        var document = await _documentRep.GetByIdAsync(version.DocumentId);
        if (document != null && document.FileId == version.FileId)
            throw Oops.Bah("不能删除当前使用的版本");

        await _versionRep.DeleteAsync(version);
    }

    /// <summary>
    /// 递增版本号
    /// </summary>
    private string IncrementVersion(string currentVersion)
    {
        if (string.IsNullOrWhiteSpace(currentVersion))
            return "1.0";

        var parts = currentVersion.Split('.');
        if (parts.Length >= 2 && int.TryParse(parts[1], out var minor))
        {
            minor++;
            return $"{parts[0]}.{minor}";
        }

        return "1.0";
    }
}

/// <summary>
/// 创建版本输入
/// </summary>
public class CreateVersionInput
{
    /// <summary>
    /// 文档ID
    /// </summary>
    [Required(ErrorMessage = "文档ID不能为空")]
    public long DocumentId { get; set; }

    /// <summary>
    /// 文件
    /// </summary>
    [Required(ErrorMessage = "文件不能为空")]
    public IFormFile File { get; set; }

    /// <summary>
    /// 变更说明
    /// </summary>
    [MaxLength(500, ErrorMessage = "变更说明长度不能超过500")]
    public string? ChangeDescription { get; set; }
}

/// <summary>
/// 回退版本输入
/// </summary>
public class RollbackVersionInput
{
    /// <summary>
    /// 版本ID
    /// </summary>
    [Required(ErrorMessage = "版本ID不能为空")]
    public long VersionId { get; set; }
}