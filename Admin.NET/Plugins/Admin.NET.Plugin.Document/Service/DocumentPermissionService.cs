// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档权限管理服务 🧩
/// </summary>
[ApiDescriptionSettings(DocumentConst.GroupName, Order = 400)]
[Route("api/document/permission")]
public class DocumentPermissionService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<DocumentPermission> _permissionRep;
    private readonly SqlSugarRepository<Document> _documentRep;
    private readonly SqlSugarRepository<DocumentCategory> _categoryRep;
    private readonly SqlSugarRepository<SysUser> _sysUserRep;
    private readonly SqlSugarRepository<SysOrg> _sysOrgRep;
    private readonly SqlSugarRepository<SysRole> _sysRoleRep;
    private readonly SysUserRoleService _sysUserRoleService;
    private readonly UserManager _userManager;

    public DocumentPermissionService(
        SqlSugarRepository<DocumentPermission> permissionRep,
        SqlSugarRepository<Document> documentRep,
        SqlSugarRepository<DocumentCategory> categoryRep,
        SqlSugarRepository<SysUser> sysUserRep,
        SqlSugarRepository<SysOrg> sysOrgRep,
        SqlSugarRepository<SysRole> sysRoleRep,
        SysUserRoleService sysUserRoleService,
        UserManager userManager)
    {
        _permissionRep = permissionRep;
        _documentRep = documentRep;
        _categoryRep = categoryRep;
        _sysUserRep = sysUserRep;
        _sysOrgRep = sysOrgRep;
        _sysRoleRep = sysRoleRep;
        _sysUserRoleService = sysUserRoleService;
        _userManager = userManager;
    }

    /// <summary>
    /// 设置文档权限 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("设置文档权限")]
    [HttpPost("set")]
    public async Task SetPermission([FromBody] DocumentPermissionInput input)
    {
        var document = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .FirstAsync(d => d.Id == input.DocumentId && !d.IsDelete);
        if (document == null)
            throw Oops.Oh("文档不存在");

        EnsureCanManagePermission(document);

        // 删除旧权限
        await _permissionRep.DeleteAsync(p => p.DocumentId == input.DocumentId);

        // 添加新权限
        var permissions = BuildPermissionEntities(input.DocumentId, input.Permissions, document.CreateUserId ?? _userManager.UserId);
        await _permissionRep.InsertRangeAsync(permissions);
    }

    /// <summary>
    /// 获取文档权限列表 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取文档权限列表")]
    [HttpGet("list")]
    public async Task<List<DocumentPermissionOutput>> GetPermissionList([FromQuery] BaseIdInput input)
    {
        var document = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .FirstAsync(d => d.Id == input.Id && !d.IsDelete);
        if (document == null)
            throw Oops.Oh("文档不存在");

        EnsureCanManagePermission(document);

        var permissions = await _permissionRep.AsQueryable()
            .Where(p => p.DocumentId == input.Id)
            .ToListAsync();

        var result = new List<DocumentPermissionOutput>();

        foreach (var p in permissions)
        {
            var output = new DocumentPermissionOutput
            {
                Id = p.Id,
                PermissionType = p.PermissionType,
                ObjectType = p.ObjectType,
                ObjectId = p.ObjectId,
                ObjectName = string.Empty
            };

            // 根据对象类型获取对象名称
            if (p.ObjectType == 1) // 用户
            {
                var user = await _sysUserRep.GetByIdAsync(p.ObjectId);
                output.ObjectName = user?.RealName ?? user?.Account ?? "未知用户";
            }
            else if (p.ObjectType == 2) // 部门
            {
                var org = await _sysOrgRep.GetByIdAsync(p.ObjectId);
                output.ObjectName = org?.Name ?? "未知部门";
            }
            else if (p.ObjectType == 3) // 角色
            {
                var role = await _sysRoleRep.GetByIdAsync(p.ObjectId);
                output.ObjectName = role?.Name ?? "未知角色";
            }

            result.Add(output);
        }

        return result;
    }

    /// <summary>
    /// 验证文档权限 🔖
    /// </summary>
    /// <param name="documentId">文档ID</param>
    /// <param name="permissionType">权限类型</param>
    /// <returns></returns>
    [DisplayName("验证文档权限")]
    [HttpGet("check")]
    public async Task<bool> CheckPermission([FromQuery] long documentId, [FromQuery] DocumentPermissionTypeEnum permissionType)
    {
        var document = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .FirstAsync(d => d.Id == documentId && !d.IsDelete);
        if (document == null)
            return false;

        // 文档创建者拥有所有权限
        if (document.CreateUserId == _userManager.UserId)
            return true;

        // 未手动配置权限的文档默认公开可查看
        if (permissionType == DocumentPermissionTypeEnum.View)
        {
            var hasExplicitPermissions = await _permissionRep.IsAnyAsync(p => p.DocumentId == documentId);
            if (!hasExplicitPermissions)
                return true;
        }

        // 获取用户角色列表
        var userRoleIds = await _sysUserRoleService.GetUserRoleIdList(_userManager.UserId);

        // 检查是否有权限
        var hasPermission = await _permissionRep.IsAnyAsync(p =>
            p.DocumentId == documentId &&
            p.PermissionType == permissionType &&
            ((p.ObjectType == 1 && p.ObjectId == _userManager.UserId) ||
             (p.ObjectType == 2 && p.ObjectId == _userManager.OrgId) ||
             (p.ObjectType == 3 && userRoleIds.Contains(p.ObjectId))));

        return hasPermission;
    }

    /// <summary>
    /// 获取用户可访问的文档列表 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("获取用户可访问的文档列表")]
    [HttpPost("accessible")]
    public async Task<SqlSugarPagedList<DocumentListOutput>> GetAccessibleDocuments([FromBody] DocumentPageInput input)
    {
        var userId = _userManager.UserId;
        var orgId = _userManager.OrgId;

        // 获取用户角色列表
        var userRoleIds = await _sysUserRoleService.GetUserRoleIdList(userId);

        // 获取用户有权限的文档ID列表
        var permissionDocumentIds = await _permissionRep.AsQueryable()
            .Where(p => (p.ObjectType == 1 && p.ObjectId == userId) ||
                       (p.ObjectType == 2 && p.ObjectId == orgId) ||
                       (p.ObjectType == 3 && userRoleIds.Contains(p.ObjectId)))
            .Select(p => p.DocumentId)
            .Distinct()
            .ToListAsync();

        var permissionScopedDocumentIds = await _permissionRep.AsQueryable()
            .Select(p => p.DocumentId)
            .Distinct()
            .ToListAsync();

        var query = _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .LeftJoin<DocumentCategory>((d, c) => d.CategoryId == c.Id)
            .Where((d, c) => !d.IsDelete)
            .Where((d, c) => d.CreateUserId == userId || !permissionScopedDocumentIds.Contains(d.Id) || permissionDocumentIds.Contains(d.Id))
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                (d, c) => d.Name.Contains(input.Keyword!.Trim()) || d.DocumentNo.Contains(input.Keyword!.Trim()))
            .WhereIF(input.CategoryId.HasValue, (d, c) => d.CategoryId == input.CategoryId)
            .WhereIF(input.DocumentType.HasValue, (d, c) => d.DocumentType == input.DocumentType)
            .WhereIF(input.Status.HasValue, (d, c) => d.Status == input.Status);

        var pagedList = await query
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
                CreateUserName = d.CreateUserName
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 格式化文件大小
        var fileIds = pagedList.Items.Select(d => d.Id).ToList();
        var documents = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .Where(d => fileIds.Contains(d.Id) && !d.IsDelete)
            .Select(d => new { d.Id, d.SizeKb })
            .ToListAsync();
        var documentDict = documents.ToDictionary(d => d.Id, d => d.SizeKb);

        foreach (var item in pagedList.Items)
        {
            if (documentDict.TryGetValue(item.Id, out var sizeKb))
            {
                item.SizeInfo = FileSizeHelper.FormatFileSize(sizeKb);
            }
        }

        return pagedList;
    }

    /// <summary>
    /// 分页查询设置了权限的文档列表（权限管理页面专用） 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("分页查询设置了权限的文档列表")]
    [HttpPost("page")]
    public async Task<SqlSugarPagedList<DocumentListOutput>> GetPermissionManagePage([FromBody] DocumentPageInput input)
    {
        var userId = _userManager.UserId;
        var isSuperAdmin = _userManager.SuperAdmin;

        // 获取所有设置了权限的文档ID列表
        var permissionDocumentIds = await _permissionRep.AsQueryable()
            .Select(p => p.DocumentId)
            .Distinct()
            .ToListAsync();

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
            .Where((d, c) => permissionDocumentIds.Contains(d.Id)) // 只查询设置了权限的文档
            .WhereIF(!isSuperAdmin, (d, c) => d.CreateUserId == userId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                (d, c) => d.Name.Contains(input.Keyword!.Trim()) || d.DocumentNo.Contains(input.Keyword!.Trim()))
            .WhereIF(categoryIds != null && categoryIds.Any(), (d, c) => d.CategoryId.HasValue && categoryIds!.Contains(d.CategoryId.Value))
            .WhereIF(input.DocumentType.HasValue, (d, c) => d.DocumentType == input.DocumentType)
            .WhereIF(input.Status.HasValue, (d, c) => d.Status == input.Status)
            .WhereIF(input.StartTime.HasValue && input.EndTime.HasValue,
                (d, c) => d.CreateTime >= input.StartTime && d.CreateTime <= input.EndTime);

        var pagedList = await query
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
                CreateUserName = d.CreateUserName
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 格式化文件大小
        var fileIds = pagedList.Items.Select(d => d.Id).ToList();
        var documents = await _documentRep.AsQueryable()
            .ClearFilter<Document>()
            .Where(d => fileIds.Contains(d.Id) && !d.IsDelete)
            .Select(d => new { d.Id, d.SizeKb })
            .ToListAsync();
        var documentDict = documents.ToDictionary(d => d.Id, d => d.SizeKb);

        foreach (var item in pagedList.Items)
        {
            if (documentDict.TryGetValue(item.Id, out var sizeKb))
            {
                item.SizeInfo = FileSizeHelper.FormatFileSize(sizeKb);
            }
        }

        return pagedList;
    }

    /// <summary>
    /// 校验当前用户是否可管理文档权限
    /// </summary>
    private void EnsureCanManagePermission(Document document)
    {
        if (_userManager.SuperAdmin || document.CreateUserId == _userManager.UserId)
            return;

        throw Oops.Oh("您没有权限设置该文档权限");
    }

    /// <summary>
    /// 构建权限实体；空权限列表默认保留创建者查看权限，避免文档变成公开可查看。
    /// </summary>
    private static List<DocumentPermission> BuildPermissionEntities(long documentId, List<DocumentPermissionItemInput>? permissionInputs, long ownerUserId)
    {
        var permissions = permissionInputs?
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
                ObjectId = ownerUserId
            });
        }

        return permissions;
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
        var allCategories = await _categoryRep.AsQueryable().Where(c => !c.IsDelete).ToListAsync();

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