// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档列表输出
/// </summary>
public class DocumentListOutput
{
    /// <summary>
    /// 文档ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 文档编号
    /// </summary>
    public string DocumentNo { get; set; } = string.Empty;

    /// <summary>
    /// 文档名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 文件URL
    /// </summary>
    public string? FileUrl { get; set; }

    /// <summary>
    /// 文档类型
    /// </summary>
    public DocumentTypeEnum DocumentType { get; set; }

    /// <summary>
    /// 文件大小信息
    /// </summary>
    public string? SizeInfo { get; set; }

    /// <summary>
    /// 缩略图URL
    /// </summary>
    public string? Thumbnail { get; set; }

    /// <summary>
    /// 分类名称
    /// </summary>
    public string? CategoryName { get; set; }

    /// <summary>
    /// 分类颜色
    /// </summary>
    public string? CategoryColor { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public DocumentStatusEnum Status { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// 创建人
    /// </summary>
    public string? CreateUserName { get; set; }

    /// <summary>
    /// 排序码
    /// </summary>
    public int Sort { get; set; }

    /// <summary>
    /// 删除时间
    /// </summary>
    public DateTime? DeleteTime { get; set; }

    /// <summary>
    /// 标签列表
    /// </summary>
    public List<DocumentTagOutput> Tags { get; set; } = new();

    /// <summary>
    /// 当前用户权限（用于前端控制按钮显示）
    /// </summary>
    public DocumentUserPermission? UserPermission { get; set; }
}

/// <summary>
/// 文档用户权限
/// </summary>
public class DocumentUserPermission
{
    /// <summary>
    /// 是否可以查看
    /// </summary>
    public bool CanView { get; set; }

    /// <summary>
    /// 是否可以下载
    /// </summary>
    public bool CanDownload { get; set; }

    /// <summary>
    /// 是否可以编辑
    /// </summary>
    public bool CanEdit { get; set; }

    /// <summary>
    /// 是否可以删除
    /// </summary>
    public bool CanDelete { get; set; }

    /// <summary>
    /// 是否可以分享
    /// </summary>
    public bool CanShare { get; set; }
}