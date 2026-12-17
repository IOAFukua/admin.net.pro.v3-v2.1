// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档管理服务 🧩
/// </summary>
[ApiDescriptionSettings(DocumentConst.GroupName, Order = 100)]
[Route("api/document")]
public class DocumentService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<Document> _documentRep;
    private readonly SqlSugarRepository<DocumentCategory> _categoryRep;
    private readonly SqlSugarRepository<DocumentTag> _tagRep;
    private readonly SqlSugarRepository<DocumentTagRelation> _tagRelationRep;
    private readonly SqlSugarRepository<DocumentVersion> _versionRep;
    private readonly SqlSugarRepository<DocumentLog> _logRep;
    private readonly SqlSugarRepository<SysFile> _sysFileRep;
    private readonly SqlSugarRepository<DocumentPermission> _permissionRep;
    private readonly SqlSugarRepository<DocumentShare> _shareRep;
    private readonly SysFileService _sysFileService;
    private readonly SysUserRoleService _sysUserRoleService;
    private readonly UserManager _userManager;
    private readonly ISqlSugarClient _db;

    public DocumentService(
        SqlSugarRepository<Document> documentRep,
        SqlSugarRepository<DocumentCategory> categoryRep,
        SqlSugarRepository<DocumentTag> tagRep,
        SqlSugarRepository<DocumentTagRelation> tagRelationRep,
        SqlSugarRepository<DocumentVersion> versionRep,
        SqlSugarRepository<DocumentLog> logRep,
        SqlSugarRepository<SysFile> sysFileRep,
        SqlSugarRepository<DocumentPermission> permissionRep,
        SqlSugarRepository<DocumentShare> shareRep,
        SysFileService sysFileService,
        SysUserRoleService sysUserRoleService,
        UserManager userManager,
        ISqlSugarClient db)
    {
        _documentRep = documentRep;
        _categoryRep = categoryRep;
        _tagRep = tagRep;
        _tagRelationRep = tagRelationRep;
        _versionRep = versionRep;
        _logRep = logRep;
        _sysFileRep = sysFileRep;
        _permissionRep = permissionRep;
        _shareRep = shareRep;
        _sysFileService = sysFileService;
        _sysUserRoleService = sysUserRoleService;
        _userManager = userManager;
        _db = db;
    }

    /// <summary>
    /// 分页查询文档 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("分页查询文档")]
    [HttpPost("page")]
    public async Task<SqlSugarPagedList<DocumentListOutput>> Page([FromBody] DocumentPageInput input)
    {
        var userId = _userManager.UserId;
        var orgId = _userManager.OrgId;

        // 获取用户角色列表
        var userRoleIds = await _sysUserRoleService.GetUserRoleIdList(userId);

        var permissionScopedDocumentIds = await GetPermissionScopedDocumentIds();
        var permissionDocumentIds = await GetUserPermissionDocumentIds(
            userId,
            orgId,
            userRoleIds,
            DocumentPermissionTypeEnum.View);

        // 如果指定了分类ID，需要获取该分类及其所有子分类的ID
        List<long>? categoryIds = null;
        if (input.CategoryId.HasValue)
        {
            categoryIds = await GetCategoryAndChildrenIdsAsync(input.CategoryId.Value);
        }

        var query = _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .LeftJoin<DocumentCategory>((d, c) => d.CategoryId == c.Id)
            .Where((d, c) => !d.IsDelete) // 过滤已删除的文档
                                          // 未手动配置权限的文档默认公开可查看；配置后按权限记录限制
                                          // 这里忽略Document数据范围过滤，避免仅本人/本部门角色看不到公共文档
            .Where((d, c) => d.CreateUserId == userId || !permissionScopedDocumentIds.Contains(d.Id) || permissionDocumentIds.Contains(d.Id))
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                (d, c) => d.Name.Contains(input.Keyword!.Trim()) || d.DocumentNo.Contains(input.Keyword!.Trim()))
            .WhereIF(categoryIds != null && categoryIds.Any(), (d, c) => d.CategoryId.HasValue && categoryIds!.Contains(d.CategoryId.Value))
            .WhereIF(input.DocumentType.HasValue, (d, c) => d.DocumentType == input.DocumentType)
            .WhereIF(input.Status.HasValue, (d, c) => d.Status == input.Status)
            .WhereIF(input.StartTime.HasValue && input.EndTime.HasValue,
                (d, c) => d.CreateTime >= input.StartTime && d.CreateTime <= input.EndTime);

        // 如果指定了标签，需要关联标签表
        if (input.TagId.HasValue)
        {
            var tagDocumentIds = await _documentRep.AsQueryable()
                .ClearFilter<Document>()
                .InnerJoin<DocumentTagRelation>((d, tr) => d.Id == tr.DocumentId)
                .Where((d, tr) => !d.IsDelete && tr.TagId == input.TagId) // 过滤已删除的文档
                .Select((d, tr) => d.Id)
                .ToListAsync();

            query = query.Where((d, c) => tagDocumentIds.Contains(d.Id));
        }

        var pagedList = await query
            .OrderBy((d, c) => d.Sort, OrderByType.Asc)
            .OrderBy((d, c) => d.CreateTime, OrderByType.Desc)
            .Select((d, c) => new DocumentListOutput
            {
                Id = d.Id,
                DocumentNo = d.DocumentNo,
                Name = d.Name,
                DocumentType = d.DocumentType,
                SizeInfo = null, // 将在后面格式化
                Thumbnail = d.Thumbnail,
                CategoryName = c.Name,
                CategoryColor = c.Color,
                Status = d.Status,
                CreateTime = d.CreateTime,
                CreateUserName = d.CreateUserName,
                Sort = d.Sort
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 填充文件URL和格式化文件大小
        var fileIds = pagedList.Items.Select(d => d.Id).ToList();
        var documents = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .Where(d => fileIds.Contains(d.Id) && !d.IsDelete)
            .ToListAsync();
        var sysFileIds = documents.Select(d => d.FileId).Distinct().ToList();
        var sysFiles = await _sysFileRep.AsQueryable().Where(f => sysFileIds.Contains(f.Id)).ToListAsync();
        var fileDict = sysFiles.ToDictionary(f => f.Id, f => f);

        // 批量加载标签数据
        var documentIds = pagedList.Items.Select(d => d.Id).ToList();
        var tagRelations = await _tagRelationRep.AsQueryable()
            .Where(tr => documentIds.Contains(tr.DocumentId))
            .ToListAsync();
        var tagIds = tagRelations.Select(tr => tr.TagId).Distinct().ToList();
        var tagsDict = new Dictionary<long, DocumentTag>();
        if (tagIds.Any())
        {
            var tags = await _tagRep.AsQueryable().Where(t => tagIds.Contains(t.Id)).ToListAsync();
            tagsDict = tags.ToDictionary(t => t.Id, t => t);
        }
        var documentTagsDict = tagRelations
            .GroupBy(tr => tr.DocumentId)
            .ToDictionary(g => g.Key, g => g.Select(tr => tr.TagId).ToList());

        // 批量查询用户权限（优化性能）
        var userPermissionsDict = await GetUserPermissionsForDocuments(documentIds, userId, orgId, userRoleIds);

        foreach (var item in pagedList.Items)
        {
            var doc = documents.FirstOrDefault(d => d.Id == item.Id);
            if (doc != null)
            {
                // 格式化文件大小
                item.SizeInfo = FileSizeHelper.FormatFileSize(doc.SizeKb);

                // 填充文件URL（只有有下载权限的用户才能获取文件URL）
                if (userPermissionsDict.TryGetValue(item.Id, out var userPermission))
                {
                    item.UserPermission = userPermission;

                    // 只有有下载权限的用户才能获取文件URL
                    if (userPermission.CanDownload && fileDict.TryGetValue(doc.FileId, out var sysFile))
                    {
                        item.FileUrl = sysFile.Url;
                        if (string.IsNullOrWhiteSpace(item.Thumbnail) && doc.DocumentType == DocumentTypeEnum.Image)
                        {
                            item.Thumbnail = sysFile.Url;
                        }
                    }
                }
                else if (fileDict.TryGetValue(doc.FileId, out var sysFile))
                {
                    // 如果没有权限信息，默认不返回文件URL（安全起见）
                    // item.FileUrl = sysFile.Url;
                    if (string.IsNullOrWhiteSpace(item.Thumbnail) && doc.DocumentType == DocumentTypeEnum.Image)
                    {
                        item.Thumbnail = sysFile.Url;
                    }
                }
            }

            // 填充标签
            if (documentTagsDict.TryGetValue(item.Id, out var docTagIds))
            {
                item.Tags = docTagIds
                    .Where(tagId => tagsDict.ContainsKey(tagId))
                    .Select(tagId => new DocumentTagOutput
                    {
                        Id = tagsDict[tagId].Id,
                        Name = tagsDict[tagId].Name,
                        Color = tagsDict[tagId].Color
                    })
                    .ToList();
            }
        }

        return pagedList;
    }

    /// <summary>
    /// 获取文档详情 ℹ️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取文档详情")]
    [HttpGet("detail")]
    public async Task<DocumentDetailOutput> Detail([FromQuery] BaseIdInput input)
    {
        var document = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .FirstAsync(d => d.Id == input.Id && !d.IsDelete);
        if (document == null)
            throw Oops.Oh("文档不存在");

        // 权限检查：文档创建者或有查看权限
        var userId = _userManager.UserId;
        var orgId = _userManager.OrgId;

        // 获取用户角色列表（在方法开始处获取，避免重复声明）
        var userRoleIds = await _sysUserRoleService.GetUserRoleIdList(userId);

        // 文档创建者拥有所有权限；未手动配置权限的文档默认公开可查看
        var hasExplicitPermissions = await HasExplicitPermissions(document.Id);
        if (document.CreateUserId != userId && hasExplicitPermissions)
        {
            // 检查是否有查看权限
            var hasPermission = await HasUserPermission(
                document.Id,
                userId,
                orgId,
                userRoleIds,
                DocumentPermissionTypeEnum.View);

            if (!hasPermission)
                throw Oops.Oh("您没有权限查看该文档");
        }

        // 提前获取用户权限信息（避免重复声明变量）
        var userPermissionsDict = await GetUserPermissionsForDocuments(new List<long> { document.Id }, userId, orgId, userRoleIds);
        userPermissionsDict.TryGetValue(document.Id, out var userPermission);

        var output = document.Adapt<DocumentDetailOutput>();

        // 获取文件信息
        var sysFile = await _sysFileRep.GetByIdAsync(document.FileId);
        if (sysFile != null)
        {
            // 填充用户权限信息（用于判断是否可以下载）
            if (userPermission != null)
            {
                output.UserPermission = userPermission;

                // 只有有下载权限的用户才能获取文件URL
                if (userPermission.CanDownload)
                {
                    output.FileUrl = sysFile.Url;
                }
            }

            // 文件路径和MD5只有有下载权限的用户才能获取
            if (output.UserPermission?.CanDownload == true)
            {
                output.FilePath = sysFile.FilePath;
                output.FileMd5 = sysFile.FileMd5;
            }

            output.SizeInfo = FileSizeHelper.FormatFileSize(document.SizeKb);
        }

        // 获取分类信息
        if (document.CategoryId.HasValue)
        {
            var category = await _categoryRep.GetByIdAsync(document.CategoryId.Value);
            if (category != null)
            {
                output.CategoryName = category.Name;
                output.CategoryColor = category.Color;
            }
        }

        // 获取标签
        var tagRelations = await _tagRelationRep.AsQueryable()
            .Where(tr => tr.DocumentId == document.Id)
            .ToListAsync();
        var tagIds = tagRelations.Select(tr => tr.TagId).ToList();
        if (tagIds.Any())
        {
            var tags = await _tagRep.AsQueryable().Where(t => tagIds.Contains(t.Id)).ToListAsync();
            output.Tags = tags.Select(t => new DocumentTagOutput
            {
                Id = t.Id,
                Name = t.Name,
                Color = t.Color
            }).ToList();
        }

        // 获取权限列表（这里简化处理，实际应该调用DocumentPermissionService）
        output.Permissions = new List<DocumentPermissionOutput>();

        // 填充用户权限信息（已在方法开始处获取）
        if (userPermission != null)
        {
            output.UserPermission = userPermission;
        }

        // 获取版本列表
        var versions = await _versionRep.AsQueryable()
            .Where(v => v.DocumentId == document.Id)
            .OrderBy(v => v.Id, OrderByType.Desc)
            .ToListAsync();
        var versionFileIds = versions.Select(v => v.FileId).Distinct().ToList();
        var versionFiles = await _sysFileRep.AsQueryable()
            .Where(f => versionFileIds.Contains(f.Id))
            .ToListAsync();
        var versionFileDict = versionFiles.ToDictionary(f => f.Id, f => f);

        output.Versions = versions.Select(v => new DocumentVersionOutput
        {
            Id = v.Id,
            Version = v.Version,
            FileId = v.FileId,
            FileUrl = versionFileDict.TryGetValue(v.FileId, out var vf) ? vf.Url : null,
            ChangeDescription = v.ChangeDescription,
            CreateTime = DateTime.Now, // DocumentVersion继承自EntityBaseId，没有CreateTime字段
            CreateUserName = null // DocumentVersion继承自EntityBaseId，没有CreateUserName字段
        }).ToList();

        return output;
    }

    /// <summary>
    /// 上传文档 ➕
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("上传文档")]
    [HttpPost("upload")]
    public async Task<DocumentOutput> Upload([FromForm] DocumentUploadInput input)
    {
        if (input.File == null || input.File.Length <= 0)
            throw Oops.Bah("文件不能为空");

        // 生成存储路径
        var options = App.GetConfig<DocumentOptions>("Document");
        var targetPath = BuildStoragePath(options, input.CategoryId);

        // 上传文件到SysFile
        var uploadInput = new UploadFileInput { File = input.File };
        var sysFile = await _sysFileService.UploadFile(uploadInput, targetPath);

        // 判断文档类型
        var documentType = FileTypeHelper.GetDocumentTypeByFileName(input.File.FileName);

        // 生成文档编号
        var documentNo = await GenerateDocumentNo(options);

        // 创建文档记录
        var document = new Document
        {
            DocumentNo = documentNo,
            Name = DocumentNamingHelper.NormalizeFileName(input.File.FileName),
            FileId = sysFile.Id,
            DocumentType = documentType,
            SizeKb = sysFile.SizeKb,
            CategoryId = input.CategoryId,
            Description = input.Description,
            Status = DocumentStatusEnum.Draft,
            Thumbnail = documentType == DocumentTypeEnum.Image ? sysFile.Url : null
        };

        await _documentRep.InsertAsync(document);

        await InsertInitialPermissions(document.Id, input.Permissions);

        // 关联标签
        if (input.TagIds != null && input.TagIds.Any())
        {
            var tagRelations = input.TagIds.Select(tagId => new DocumentTagRelation
            {
                DocumentId = document.Id,
                TagId = tagId
            }).ToList();
            await _tagRelationRep.InsertRangeAsync(tagRelations);

            // 更新标签使用次数
            await _tagRep.AsUpdateable()
                .SetColumns(t => new DocumentTag { UseCount = t.UseCount + 1 })
                .Where(t => input.TagIds.Contains(t.Id))
                .ExecuteCommandAsync();
        }

        // 创建版本记录
        var version = new DocumentVersion
        {
            DocumentId = document.Id,
            Version = "1.0",
            FileId = sysFile.Id,
            ChangeDescription = "初始版本"
        };
        await _versionRep.InsertAsync(version);

        // 记录操作日志
        await RecordLog(document.Id, DocumentOperationTypeEnum.Upload, "上传文档");

        // 返回结果
        var output = document.Adapt<DocumentOutput>();
        output.FileUrl = sysFile.Url;
        output.SizeInfo = FileSizeHelper.FormatFileSize(document.SizeKb);

        return output;
    }

    /// <summary>
    /// 新增文档 ➕
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("新增文档")]
    [HttpPost("add")]
    public async Task<long> Add([FromBody] DocumentAddInput input)
    {
        // 验证文件是否存在
        var sysFile = await _sysFileRep.GetByIdAsync(input.FileId);
        if (sysFile == null)
            throw Oops.Bah("文件不存在");

        // 生成文档编号
        var options = App.GetConfig<DocumentOptions>("Document");
        var documentNo = await GenerateDocumentNo(options);

        // 判断文档类型
        var documentType = FileTypeHelper.GetDocumentTypeByFileName(sysFile.FileName ?? "");

        // 创建文档记录
        var document = new Document
        {
            DocumentNo = documentNo,
            Name = input.Name,
            FileId = input.FileId,
            DocumentType = documentType,
            SizeKb = sysFile.SizeKb,
            CategoryId = input.CategoryId,
            Description = input.Description,
            Status = DocumentStatusEnum.Draft,
            Thumbnail = documentType == DocumentTypeEnum.Image ? sysFile.Url : null,
            Sort = input.Sort
        };

        await _documentRep.InsertAsync(document);

        await InsertInitialPermissions(document.Id, null);

        // 关联标签
        if (input.TagIds != null && input.TagIds.Any())
        {
            var tagRelations = input.TagIds.Select(tagId => new DocumentTagRelation
            {
                DocumentId = document.Id,
                TagId = tagId
            }).ToList();
            await _tagRelationRep.InsertRangeAsync(tagRelations);

            // 更新标签使用次数
            await _tagRep.AsUpdateable()
                .SetColumns(t => new DocumentTag { UseCount = t.UseCount + 1 })
                .Where(t => input.TagIds.Contains(t.Id))
                .ExecuteCommandAsync();
        }

        // 创建版本记录
        var version = new DocumentVersion
        {
            DocumentId = document.Id,
            Version = "1.0",
            FileId = input.FileId,
            ChangeDescription = "初始版本"
        };
        await _versionRep.InsertAsync(version);

        // 记录操作日志
        await RecordLog(document.Id, DocumentOperationTypeEnum.Upload, "新增文档");

        return document.Id;
    }

    /// <summary>
    /// 更新文档 ✏️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("更新文档")]
    [HttpPost("update")]
    public async Task Update([FromBody] DocumentUpdateInput input)
    {
        var document = await _documentRep.GetByIdAsync(input.Id);
        if (document == null)
            throw Oops.Oh("文档不存在");

        // 权限检查：文档创建者或有编辑权限
        var userId = _userManager.UserId;
        var orgId = _userManager.OrgId;

        // 文档创建者拥有所有权限
        if (document.CreateUserId != userId)
        {
            // 获取用户角色列表
            var userRoleIds = await _sysUserRoleService.GetUserRoleIdList(userId);

            // 检查是否有编辑权限
            var hasPermission = await _permissionRep.IsAnyAsync(p =>
                p.DocumentId == document.Id &&
                p.PermissionType == DocumentPermissionTypeEnum.Edit &&
                ((p.ObjectType == 1 && p.ObjectId == userId) ||
                 (p.ObjectType == 2 && p.ObjectId == orgId) ||
                 (p.ObjectType == 3 && userRoleIds.Contains(p.ObjectId))));

            if (!hasPermission)
                throw Oops.Oh("您没有权限编辑该文档");
        }

        // 只更新非null的字段，支持部分更新
        if (input.Name != null)
        {
            document.Name = input.Name;
        }
        if (input.CategoryId.HasValue)
        {
            document.CategoryId = input.CategoryId;
        }
        if (input.Description != null)
        {
            document.Description = input.Description;
        }
        if (input.Status.HasValue)
        {
            document.Status = input.Status.Value;
        }
        if (input.Sort.HasValue)
        {
            document.Sort = input.Sort.Value;
        }

        await _documentRep.UpdateAsync(document);

        // 更新标签关联
        if (input.TagIds != null)
        {
            // 删除旧标签关联
            await _tagRelationRep.DeleteAsync(tr => tr.DocumentId == document.Id);

            // 添加新标签关联
            if (input.TagIds.Any())
            {
                var tagRelations = input.TagIds.Select(tagId => new DocumentTagRelation
                {
                    DocumentId = document.Id,
                    TagId = tagId
                }).ToList();
                await _tagRelationRep.InsertRangeAsync(tagRelations);

                // 更新标签使用次数
                await _tagRep.AsUpdateable()
                    .SetColumns(t => new DocumentTag { UseCount = t.UseCount + 1 })
                    .Where(t => input.TagIds.Contains(t.Id))
                    .ExecuteCommandAsync();
            }
        }

        // 记录操作日志
        await RecordLog(document.Id, DocumentOperationTypeEnum.Rename, "更新文档");
    }

    /// <summary>
    /// 删除文档 🗑️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("删除文档")]
    [HttpPost("delete")]
    public async Task Delete([FromBody] BaseIdInput input)
    {
        var document = await _documentRep.GetByIdAsync(input.Id);
        if (document == null)
            throw Oops.Oh("文档不存在");

        // 权限检查：文档创建者或有删除权限
        var userId = _userManager.UserId;
        var orgId = _userManager.OrgId;

        // 文档创建者拥有所有权限
        if (document.CreateUserId != userId)
        {
            // 获取用户角色列表
            var userRoleIds = await _sysUserRoleService.GetUserRoleIdList(userId);

            // 检查是否有删除权限
            var hasPermission = await _permissionRep.IsAnyAsync(p =>
                p.DocumentId == document.Id &&
                p.PermissionType == DocumentPermissionTypeEnum.Delete &&
                ((p.ObjectType == 1 && p.ObjectId == userId) ||
                 (p.ObjectType == 2 && p.ObjectId == orgId) ||
                 (p.ObjectType == 3 && userRoleIds.Contains(p.ObjectId))));

            if (!hasPermission)
                throw Oops.Oh("您没有权限删除该文档");
        }

        // 软删除文档
        await _documentRep.FakeDeleteAsync(document);

        // 记录操作日志
        await RecordLog(document.Id, DocumentOperationTypeEnum.Delete, "删除文档");
    }

    /// <summary>
    /// 查询回收站文档列表 🗂️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("查询回收站文档列表")]
    [HttpPost("recycle/page")]
    public async Task<SqlSugarPagedList<DocumentListOutput>> RecyclePage([FromBody] DocumentPageInput input)
    {
        var userId = _userManager.UserId;
        var isSuperAdmin = _userManager.SuperAdmin;

        // 使用 ClearFilter 禁用软删除过滤器，查询已删除的文档
        var query = _documentRep.AsQueryable()
            .ClearFilter<IDeletedFilter>()
            .LeftJoin<DocumentCategory>((d, c) => d.CategoryId == c.Id)
            .Where((d, c) => d.IsDelete) // 只查询已删除的文档
            .WhereIF(!isSuperAdmin, (d, c) => d.CreateUserId == userId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                (d, c) => d.Name.Contains(input.Keyword!.Trim()) || d.DocumentNo.Contains(input.Keyword!.Trim()))
            .WhereIF(input.CategoryId.HasValue, (d, c) => d.CategoryId == input.CategoryId)
            .WhereIF(input.DocumentType.HasValue, (d, c) => d.DocumentType == input.DocumentType)
            .WhereIF(input.StartTime.HasValue && input.EndTime.HasValue,
                (d, c) => d.DeleteTime >= input.StartTime && d.DeleteTime <= input.EndTime)
            .OrderBy((d, c) => d.DeleteTime, OrderByType.Desc);

        var pagedList = await query
            .Select((d, c) => new DocumentListOutput
            {
                Id = d.Id,
                DocumentNo = d.DocumentNo,
                Name = d.Name,
                DocumentType = d.DocumentType,
                SizeInfo = null, // 将在后面格式化
                Thumbnail = d.Thumbnail,
                CategoryName = c.Name,
                CategoryColor = c.Color,
                Status = d.Status,
                CreateTime = d.CreateTime,
                CreateUserName = d.CreateUserName,
                DeleteTime = d.DeleteTime // 回收站需要显示删除时间
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 填充文件URL和格式化文件大小
        var fileIds = pagedList.Items.Select(d => d.Id).ToList();
        var documents = await _documentRep.AsQueryable()
            .ClearFilter<IDeletedFilter>()
            .Where(d => fileIds.Contains(d.Id))
            .ToListAsync();
        var sysFileIds = documents.Select(d => d.FileId).Distinct().ToList();
        var sysFiles = await _sysFileRep.AsQueryable().Where(f => sysFileIds.Contains(f.Id)).ToListAsync();
        var fileDict = sysFiles.ToDictionary(f => f.Id, f => f);

        foreach (var item in pagedList.Items)
        {
            var doc = documents.FirstOrDefault(d => d.Id == item.Id);
            if (doc != null)
            {
                // 格式化文件大小
                item.SizeInfo = FileSizeHelper.FormatFileSize(doc.SizeKb);

                // 填充文件URL
                if (doc.FileId > 0 && fileDict.TryGetValue(doc.FileId, out var sysFile))
                {
                    item.FileUrl = sysFile.Url;
                    if (string.IsNullOrWhiteSpace(item.Thumbnail) && doc.DocumentType == DocumentTypeEnum.Image)
                    {
                        item.Thumbnail = sysFile.Url;
                    }
                }
            }
        }

        return pagedList;
    }

    /// <summary>
    /// 恢复文档 🔄
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("恢复文档")]
    [HttpPost("recycle/restore")]
    public async Task Restore([FromBody] BaseIdInput input)
    {
        // 使用 ClearFilter 查询已删除的文档
        var document = await _documentRep.AsQueryable()
            .ClearFilter<IDeletedFilter>()
            .FirstAsync(d => d.Id == input.Id && d.IsDelete);

        if (document == null)
            throw Oops.Oh("文档不存在或未被删除");

        EnsureCanManageRecycleDocument(document);

        // 恢复文档（将 IsDelete 设置为 false）
        document.IsDelete = false;
        document.DeleteTime = null;
        await _documentRep.UpdateAsync(document);

        // 记录操作日志
        await RecordLog(document.Id, DocumentOperationTypeEnum.Restore, "恢复文档");
    }

    /// <summary>
    /// 彻底删除文档 🗑️
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("彻底删除文档")]
    [HttpPost("recycle/delete")]
    public async Task DeletePermanently([FromBody] BaseIdInput input)
    {
        // 使用 ClearFilter 查询已删除的文档
        var document = await _documentRep.AsQueryable()
            .ClearFilter<IDeletedFilter>()
            .FirstAsync(d => d.Id == input.Id && d.IsDelete);

        if (document == null)
            throw Oops.Oh("文档不存在或未被删除");

        EnsureCanManageRecycleDocument(document);

        // 物理删除文档
        await _documentRep.DeleteByIdAsync(document.Id);

        // 删除关联的标签关系
        await _tagRelationRep.DeleteAsync(tr => tr.DocumentId == document.Id);

        // 删除关联的文件（如果需要）
        if (document.FileId > 0)
        {
            try
            {
                await _sysFileRep.DeleteByIdAsync(document.FileId);
            }
            catch
            {
                // 如果文件被其他文档引用，忽略错误
            }
        }

        // 记录操作日志
        await RecordLog(document.Id, DocumentOperationTypeEnum.DeletePermanently, "彻底删除文档");
    }

    /// <summary>
    /// 校验当前用户是否可管理回收站文档
    /// </summary>
    private void EnsureCanManageRecycleDocument(Document document)
    {
        if (_userManager.SuperAdmin || document.CreateUserId == _userManager.UserId)
            return;

        throw Oops.Oh("您没有权限操作该回收站文档");
    }

    /// <summary>
    /// 下载文档 📥
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("下载文档")]
    [HttpPost("download")]
    public async Task<IActionResult> Download([FromBody] BaseIdInput input)
    {
        var document = await _documentRep.GetByIdAsync(input.Id);
        if (document == null)
            throw Oops.Oh("文档不存在");

        // 权限检查：文档创建者或有下载权限
        var userId = _userManager.UserId;
        var orgId = _userManager.OrgId;

        // 文档创建者拥有所有权限
        if (document.CreateUserId != userId)
        {
            // 获取用户角色列表
            var userRoleIds = await _sysUserRoleService.GetUserRoleIdList(userId);

            // 检查是否有下载权限
            var hasPermission = await _permissionRep.IsAnyAsync(p =>
                p.DocumentId == document.Id &&
                p.PermissionType == DocumentPermissionTypeEnum.Download &&
                ((p.ObjectType == 1 && p.ObjectId == userId) ||
                 (p.ObjectType == 2 && p.ObjectId == orgId) ||
                 (p.ObjectType == 3 && userRoleIds.Contains(p.ObjectId))));

            if (!hasPermission)
                throw Oops.Oh("您没有权限下载该文档");
        }

        var sysFile = await _sysFileRep.GetByIdAsync(document.FileId);
        if (sysFile == null)
            throw Oops.Oh("文件不存在");

        // 更新访问记录
        document.LastAccessTime = DateTime.Now;
        document.AccessCount++;
        await _documentRep.UpdateAsync(document);

        // 记录操作日志
        await RecordLog(document.Id, DocumentOperationTypeEnum.Download, "下载文档");

        // 调用SysFileService下载文件
        return await _sysFileService.DownloadFile(new SysFile { Id = sysFile.Id });
    }

    /// <summary>
    /// 搜索文档 🔍
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("搜索文档")]
    [HttpPost("search")]
    public async Task<SqlSugarPagedList<DocumentListOutput>> Search([FromBody] DocumentSearchInput input)
    {
        var userId = _userManager.UserId;
        var orgId = _userManager.OrgId;

        // 获取用户角色列表
        var userRoleIds = await _sysUserRoleService.GetUserRoleIdList(userId);

        var permissionScopedDocumentIds = await GetPermissionScopedDocumentIds();
        var permissionDocumentIds = await GetUserPermissionDocumentIds(
            userId,
            orgId,
            userRoleIds,
            DocumentPermissionTypeEnum.View);

        var query = _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .LeftJoin<DocumentCategory>((d, c) => d.CategoryId == c.Id)
            .Where((d, c) => !d.IsDelete) // 过滤已删除的文档
                                          // 未手动配置权限的文档默认公开可查看；配置后按权限记录限制
            .Where((d, c) => d.CreateUserId == userId || !permissionScopedDocumentIds.Contains(d.Id) || permissionDocumentIds.Contains(d.Id));

        // 关键字搜索
        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            var keyword = input.Keyword.Trim();
            query = query.Where((d, c) =>
                d.Name.Contains(keyword) ||
                d.DocumentNo.Contains(keyword) ||
                (d.Description != null && d.Description.Contains(keyword)));
        }

        // 分类筛选
        if (input.CategoryId.HasValue)
        {
            query = query.Where((d, c) => d.CategoryId == input.CategoryId);
        }

        // 类型筛选
        if (input.DocumentType.HasValue)
        {
            query = query.Where((d, c) => d.DocumentType == input.DocumentType);
        }

        // 标签筛选
        if (input.TagIds != null && input.TagIds.Any())
        {
            var tagQuery = await _documentRep.AsQueryable()
                .ClearFilter<Document>()
                .InnerJoin<DocumentTagRelation>((d, tr) => d.Id == tr.DocumentId)
                .Where((d, tr) => !d.IsDelete && input.TagIds.Contains(tr.TagId))
                .Select((d, tr) => d.Id)
                .ToListAsync();

            query = query.Where((d, c) => tagQuery.Contains(d.Id));
        }

        // 时间范围筛选
        if (input.StartTime.HasValue && input.EndTime.HasValue)
        {
            query = query.Where((d, c) => d.CreateTime >= input.StartTime && d.CreateTime <= input.EndTime);
        }

        var pagedList = await query
            .OrderBy((d, c) => d.Sort, OrderByType.Asc)
            .OrderBy((d, c) => d.CreateTime, OrderByType.Desc)
            .Select((d, c) => new DocumentListOutput
            {
                Id = d.Id,
                DocumentNo = d.DocumentNo,
                Name = d.Name,
                DocumentType = d.DocumentType,
                SizeInfo = null, // 将在后面格式化
                Thumbnail = d.Thumbnail,
                CategoryName = c.Name,
                CategoryColor = c.Color,
                Status = d.Status,
                CreateTime = d.CreateTime,
                CreateUserName = d.CreateUserName,
                Sort = d.Sort
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 填充文件URL和格式化文件大小
        var fileIds = pagedList.Items.Select(d => d.Id).ToList();
        var documents = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .Where(d => fileIds.Contains(d.Id) && !d.IsDelete)
            .ToListAsync();
        var sysFileIds = documents.Select(d => d.FileId).Distinct().ToList();
        var sysFiles = await _sysFileRep.AsQueryable().Where(f => sysFileIds.Contains(f.Id)).ToListAsync();
        var fileDict = sysFiles.ToDictionary(f => f.Id, f => f);

        foreach (var item in pagedList.Items)
        {
            var doc = documents.FirstOrDefault(d => d.Id == item.Id);
            if (doc != null)
            {
                // 格式化文件大小
                item.SizeInfo = FileSizeHelper.FormatFileSize(doc.SizeKb);

                // 填充文件URL
                if (fileDict.TryGetValue(doc.FileId, out var sysFile))
                {
                    item.FileUrl = sysFile.Url;
                    if (string.IsNullOrWhiteSpace(item.Thumbnail) && doc.DocumentType == DocumentTypeEnum.Image)
                    {
                        item.Thumbnail = sysFile.Url;
                    }
                }
            }
        }

        return pagedList;
    }

    /// <summary>
    /// 获取文档统计 📊
    /// </summary>
    /// <returns></returns>
    [DisplayName("获取文档统计")]
    [HttpGet("statistics")]
    public async Task<DocumentStatisticsOutput> GetStatistics()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        // 总文档数和总大小（框架自动过滤已删除的文档）
        var allDocuments = await _documentRep.AsQueryable().ToListAsync();
        var totalStats = new
        {
            TotalCount = allDocuments.Count,
            TotalSizeKb = allDocuments.Sum(d => d.SizeKb)
        };

        // 今日上传：统计今天创建的文档
        var todayUploadCount = await _documentRep.AsQueryable().Where(d => d.CreateTime >= today && d.CreateTime < tomorrow).CountAsync();

        // 今日下载：统计今天下载的日志（保留原有逻辑）
        var todayDownloadCount = await _logRep.AsQueryable().Where(l => l.OperationType == DocumentOperationTypeEnum.Download).CountAsync();

        // 今日访问：统计今天LastAccessTime更新的文档
        var todayAccessCount = await _documentRep.AsQueryable()
            .Where(d => d.LastAccessTime.HasValue && d.LastAccessTime >= today && d.LastAccessTime < tomorrow).CountAsync();

        // 分享统计
        var totalShareCount = await _shareRep.AsQueryable().CountAsync();

        // 回收站统计：统计已删除的文档
        var recycleCount = await _documentRep.AsQueryable().ClearFilter<IDeletedFilter>().Where(d => d.IsDelete).CountAsync();

        // 按类型统计（框架自动过滤已删除的文档）
        var documentsByType = await _documentRep.AsQueryable().OrderBy(u => u.DocumentType).ToListAsync();
        var typeStats = documentsByType.GroupBy(d => new { d.DocumentType })
            .Select(g => new DocumentTypeStatistics
            {
                DocumentType = g.Key.DocumentType,
                Count = g.Count(),
                SizeKb = g.Sum(d => d.SizeKb),
            }).ToList();

        // 按分类统计（框架自动过滤已删除的文档）
        var documentsWithCategory = await _documentRep.AsQueryable()
            .LeftJoin<DocumentCategory>((d, c) => d.CategoryId == c.Id)
            .Select((d, c) => new { Document = d, CategoryName = c.Name ?? "未分类", CategoryId = d.CategoryId })
            .ToListAsync();
        var categoryStats = documentsWithCategory
            .GroupBy(x => new { x.CategoryId, x.CategoryName })
            .Select(g => new DocumentCategoryStatistics
            {
                CategoryId = g.Key.CategoryId ?? 0,
                CategoryName = g.Key.CategoryName,
                Count = g.Count(),
                SizeKb = g.Sum(x => x.Document.SizeKb)
            })
            .ToList();

        return new DocumentStatisticsOutput
        {
            TotalCount = totalStats?.TotalCount ?? 0,
            TotalSizeKb = totalStats?.TotalSizeKb ?? 0,
            TotalSizeInfo = FileSizeHelper.FormatFileSize(totalStats?.TotalSizeKb ?? 0),
            TodayUploadCount = todayUploadCount,
            TodayDownloadCount = todayDownloadCount,
            TodayAccessCount = todayAccessCount,
            TotalShareCount = totalShareCount,
            RecycleCount = recycleCount,
            TypeStatistics = typeStats,
            CategoryStatistics = categoryStats
        };
    }

    /// <summary>
    /// 写入初始权限；没有显式授权对象时默认仅创建者可见，避免新文档落入公开可查看状态。
    /// </summary>
    private async Task InsertInitialPermissions(long documentId, List<DocumentPermissionItemInput>? inputPermissions)
    {
        var permissions = inputPermissions?
            .Where(p => p.ObjectIds != null
                        && p.ObjectIds.Any()
                        && p.ObjectType is >= 1 and <= 3
                        && Enum.IsDefined(typeof(DocumentPermissionTypeEnum), p.PermissionType))
            .SelectMany(p => p.ObjectIds
                .Where(objectId => objectId > 0)
                .Distinct()
                .Select(objectId => new DocumentPermission
                {
                    DocumentId = documentId,
                    PermissionType = p.PermissionType,
                    ObjectType = p.ObjectType,
                    ObjectId = objectId
                }))
            .GroupBy(p => new { p.DocumentId, p.PermissionType, p.ObjectType, p.ObjectId })
            .Select(g => g.First())
            .ToList() ?? new List<DocumentPermission>();

        if (!permissions.Any())
        {
            permissions.Add(new DocumentPermission
            {
                DocumentId = documentId,
                PermissionType = DocumentPermissionTypeEnum.View,
                ObjectType = 1,
                ObjectId = _userManager.UserId
            });
        }

        await _permissionRep.InsertRangeAsync(permissions);
    }

    /// <summary>
    /// 生成文档编号
    /// </summary>
    private async Task<string> GenerateDocumentNo(DocumentOptions options)
    {
        var today = DateTime.Today;
        var count = await _documentRep.AsQueryable()
            .Where(d => d.CreateTime >= today && d.CreateTime < today.AddDays(1))
            .CountAsync();

        var sequenceNo = count + 1;
        return DocumentNamingHelper.GenerateDocumentNo(
            options.Naming.NumberPrefix,
            options.Naming.NumberRule,
            sequenceNo);
    }

    /// <summary>
    /// 构建存储路径（与框架 Upload.Path 一致，默认 upload/yyyy/MM/dd，便于走 /upload 静态资源代理）
    /// </summary>
    private string BuildStoragePath(DocumentOptions options, long? categoryId)
    {
        var basePath = ResolveStorageBasePath(options);
        var pathParts = new List<string> { basePath };

        if (options.Storage.UseDatePath)
        {
            var now = DateTime.Now;
            pathParts.Add(now.ToString("yyyy"));
            pathParts.Add(now.ToString("MM"));
            pathParts.Add(now.ToString("dd"));
        }

        if (options.Storage.UseCategoryPath && categoryId.HasValue)
        {
            var category = _categoryRep.GetByIdAsync(categoryId.Value).Result;
            if (category != null && !string.IsNullOrWhiteSpace(category.Code))
            {
                pathParts.Add(category.Code);
            }
        }

        return string.Join("/", pathParts);
    }

    /// <summary>
    /// 解析存储根路径：优先 Document.Storage.BasePath，否则取 Upload.Path 首段（通常为 upload）
    /// </summary>
    private static string ResolveStorageBasePath(DocumentOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.Storage.BasePath))
            return options.Storage.BasePath.Trim().Trim('/');

        var uploadPath = App.GetConfig<UploadOptions>("Upload")?.Path;
        if (!string.IsNullOrWhiteSpace(uploadPath))
        {
            var firstSegment = uploadPath.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(firstSegment))
                return firstSegment;
        }

        return DocumentConst.DefaultStoragePath.Split('/').First();
    }

    /// <summary>
    /// 记录操作日志
    /// </summary>
    private async Task RecordLog(long documentId, DocumentOperationTypeEnum operationType, string description)
    {
        var log = new DocumentLog
        {
            DocumentId = documentId,
            OperationType = operationType,
            OperatorId = _userManager.UserId,
            OperatorName = _userManager.RealName,
            IpAddress = App.HttpContext?.GetRemoteIpAddressToIPv4(),
            Description = description
        };
        await _logRep.InsertAsync(log);
    }

    /// <summary>
    /// 获取已手动配置权限的文档ID
    /// </summary>
    private async Task<List<long>> GetPermissionScopedDocumentIds()
    {
        return await _permissionRep.AsQueryable()
            .Select(p => p.DocumentId)
            .Distinct()
            .ToListAsync();
    }

    /// <summary>
    /// 获取用户拥有指定权限的文档ID
    /// </summary>
    private async Task<List<long>> GetUserPermissionDocumentIds(
        long userId,
        long orgId,
        List<long> userRoleIds,
        DocumentPermissionTypeEnum permissionType)
    {
        return await _permissionRep.AsQueryable()
            .Where(p => p.PermissionType == permissionType &&
                       ((p.ObjectType == 1 && p.ObjectId == userId) ||
                        (p.ObjectType == 2 && p.ObjectId == orgId) ||
                        (p.ObjectType == 3 && userRoleIds.Contains(p.ObjectId))))
            .Select(p => p.DocumentId)
            .Distinct()
            .ToListAsync();
    }

    /// <summary>
    /// 判断文档是否已手动配置权限
    /// </summary>
    private async Task<bool> HasExplicitPermissions(long documentId)
    {
        return await _permissionRep.IsAnyAsync(p => p.DocumentId == documentId);
    }

    /// <summary>
    /// 判断用户是否拥有文档指定权限
    /// </summary>
    private async Task<bool> HasUserPermission(
        long documentId,
        long userId,
        long orgId,
        List<long> userRoleIds,
        DocumentPermissionTypeEnum permissionType)
    {
        return await _permissionRep.IsAnyAsync(p =>
            p.DocumentId == documentId &&
            p.PermissionType == permissionType &&
            ((p.ObjectType == 1 && p.ObjectId == userId) ||
             (p.ObjectType == 2 && p.ObjectId == orgId) ||
             (p.ObjectType == 3 && userRoleIds.Contains(p.ObjectId))));
    }

    /// <summary>
    /// 批量获取用户对文档的权限信息
    /// </summary>
    private async Task<Dictionary<long, DocumentUserPermission>> GetUserPermissionsForDocuments(
        List<long> documentIds,
        long userId,
        long orgId,
        List<long> userRoleIds)
    {
        if (documentIds == null || !documentIds.Any())
            return new Dictionary<long, DocumentUserPermission>();

        // 获取文档信息（用于判断是否是创建者）
        var documents = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .Where(d => documentIds.Contains(d.Id))
            .Select(d => new { d.Id, d.CreateUserId })
            .ToListAsync();

        var permissionScopedDocumentIds = await _permissionRep.AsQueryable()
            .Where(p => documentIds.Contains(p.DocumentId))
            .Select(p => p.DocumentId)
            .Distinct()
            .ToListAsync();

        // 批量查询所有权限
        var allPermissions = await _permissionRep.AsQueryable()
            .Where(p => documentIds.Contains(p.DocumentId) &&
                       ((p.ObjectType == 1 && p.ObjectId == userId) ||
                        (p.ObjectType == 2 && p.ObjectId == orgId) ||
                        (p.ObjectType == 3 && userRoleIds.Contains(p.ObjectId))))
            .Select(p => new
            {
                p.DocumentId,
                p.PermissionType
            })
            .ToListAsync();

        // 按文档ID分组权限
        var permissionsByDocument = allPermissions
            .GroupBy(p => p.DocumentId)
            .ToDictionary(g => g.Key, g => g.Select(p => p.PermissionType).ToList());

        // 构建权限字典
        var result = new Dictionary<long, DocumentUserPermission>();
        foreach (var doc in documents)
        {
            var isCreator = doc.CreateUserId == userId;
            var hasPermissions = permissionsByDocument.TryGetValue(doc.Id, out var perms);
            var isPublicView = !permissionScopedDocumentIds.Contains(doc.Id);
            var permission = new DocumentUserPermission
            {
                // 文档创建者拥有所有权限；未手动配置权限的文档默认公开可查看
                CanView = isCreator || isPublicView || (hasPermissions && perms.Contains(DocumentPermissionTypeEnum.View)),
                CanDownload = isCreator || (hasPermissions && perms.Contains(DocumentPermissionTypeEnum.Download)),
                CanEdit = isCreator || (hasPermissions && perms.Contains(DocumentPermissionTypeEnum.Edit)),
                CanDelete = isCreator || (hasPermissions && perms.Contains(DocumentPermissionTypeEnum.Delete)),
                CanShare = isCreator || (hasPermissions && perms.Contains(DocumentPermissionTypeEnum.Share))
            };
            result[doc.Id] = permission;
        }

        return result;
    }

    /// <summary>
    /// 递归获取分类及其所有子分类的ID
    /// </summary>
    /// <param name="categoryId">分类ID</param>
    /// <returns>分类ID及其所有子分类ID的列表</returns>
    private async Task<List<long>> GetCategoryAndChildrenIdsAsync(long categoryId)
    {
        var result = new List<long> { categoryId };

        // 获取所有分类
        var allCategories = await _categoryRep.AsQueryable().ToListAsync();

        // 递归获取子分类
        void GetChildrenIds(long parentId)
        {
            var children = allCategories.Where(c => c.ParentId == parentId).ToList();
            foreach (var child in children)
            {
                result.Add(child.Id);
                GetChildrenIds(child.Id);
            }
        }

        GetChildrenIds(categoryId);
        return result;
    }
}